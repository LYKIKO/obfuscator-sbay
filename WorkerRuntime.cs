using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Web.Script.Serialization;

// Each installation has its own working directory. Only a tested worker becomes active.
sealed class WorkerRuntime {
    const string Api="https://api.github.com/repos/LYKIKO/obfuscator-sbay/git/";
    static readonly string[] Files={"worker.cjs","server.js","levels.js","package.json","package-lock.json"};
    readonly string root, pointer;
    readonly Dictionary<string,byte[]> bundled=new Dictionary<string,byte[]>();
    readonly HttpClient http;
    public string DirectoryPath {get; private set;}

    public WorkerRuntime(string root,HttpClient http){
        this.root=root;
        this.http=http;
        foreach(var name in Files){
            using(var reader=new StreamReader(typeof(WorkerRuntime).Assembly.GetManifestResourceStream(name)))
                bundled[name]=Encoding.UTF8.GetBytes(reader.ReadToEnd().Replace("\r\n","\n"));
        }
        // A new EXE with a different bundled engine should not inherit an older worker.
        pointer=Path.Combine(root,"active-"+Fingerprint(bundled)+".txt");
    }

    public static WorkerRuntime Create(){
        ServicePointManager.SecurityProtocol|=SecurityProtocolType.Tls12;
        var client=new HttpClient(new HttpClientHandler {AllowAutoRedirect=false}){
            Timeout=TimeSpan.FromSeconds(12),MaxResponseContentBufferSize=2*1024*1024
        };
        client.DefaultRequestHeaders.UserAgent.ParseAdd("SbayObfuscator/1.0");
        return new WorkerRuntime(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "SbayObfuscator"),client);
    }

    static string Hex(byte[] bytes){return BitConverter.ToString(bytes).Replace("-","").ToLowerInvariant();}
    static string Fingerprint(Dictionary<string,byte[]> data){
        using(var sha=SHA256.Create()){
            var hashes=Files.SelectMany(name=>sha.ComputeHash(data[name])).ToArray();
            return Hex(sha.ComputeHash(hashes)).Substring(0,24);
        }
    }
    // Git blob IDs include a length-prefixed header, unlike ordinary file hashes.
    static string BlobId(byte[] data){
        var header=Encoding.ASCII.GetBytes("blob "+data.Length+"\0");
        using(var sha=SHA1.Create())return Hex(sha.ComputeHash(header.Concat(data).ToArray()));
    }

    bool Load(){
        if(!File.Exists(pointer))return false;
        var id=File.ReadAllText(pointer);
        if(!Regex.IsMatch(id,@"\A[a-f0-9]{24}-[a-f0-9]{8}\z"))return false;
        var path=Path.Combine(root,id);
        if(!Files.All(name=>File.Exists(Path.Combine(path,name))))return false;
        var data=Files.ToDictionary(name=>name,name=>File.ReadAllBytes(Path.Combine(path,name)));
        if(!id.StartsWith(Fingerprint(data)+"-",StringComparison.Ordinal))return false;
        if(!File.Exists(Path.Combine(path,"node_modules","javascript-obfuscator","package.json")) ||
           !File.Exists(Path.Combine(path,"node_modules","css-tree","package.json")))return false;
        DirectoryPath=path;
        return true;
    }

    class Tree { public Entry[] tree {get;set;} }
    class Entry { public string path {get;set;} public string type {get;set;} public string sha {get;set;} public int size {get;set;} }
    class Blob { public string content {get;set;} public string encoding {get;set;} }

    async Task<Dictionary<string,string>> Latest(){
        var json=await http.GetStringAsync(Api+"trees/main");
        var entries=new JavaScriptSerializer().Deserialize<Tree>(json).tree;
        var ids=new Dictionary<string,string>();
        foreach(var name in Files){
            var file=entries.SingleOrDefault(e=>e.path==name);
            if(file==null || file.type!="blob" || file.size<1 || file.size>1024*1024 ||
               !Regex.IsMatch(file.sha??"",@"\A[0-9a-f]{40}\z"))
                throw new InvalidDataException("Invalid update entry for "+name+".");
            ids[name]=file.sha;
        }
        return ids;
    }

    async Task<byte[]> Download(string name,string id,bool approved){
        var json=await http.GetStringAsync(Api+"blobs/"+id);
        var blob=new JavaScriptSerializer().Deserialize<Blob>(json);
        if(blob.encoding!="base64")throw new InvalidDataException("Unexpected GitHub response.");
        var bytes=Convert.FromBase64String(blob.content);
        if(BlobId(bytes)!=id || (!approved && !bytes.SequenceEqual(bundled[name])))
            throw new InvalidDataException("Downloaded file failed verification: "+name);
        return bytes;
    }

    public async Task<string> Check(bool manual,Func<string,bool> approve,Action<string> status){
        FindNode();
        if(!manual && Load())return "Worker ready.";
        status("Checking worker files on GitHub...");
        var data=bundled;
        string message;
        try {
            var ids=await Latest();
            var existing=new Dictionary<string,byte[]>(bundled);
            if(DirectoryPath!=null){
                foreach(var name in Files){
                    string path=Path.Combine(DirectoryPath,name);
                    if(File.Exists(path))existing[name]=File.ReadAllBytes(path);
                }
            }
            var changes=Files.Where(name=>BlobId(existing[name])!=ids[name]).ToArray();
            if(DirectoryPath!=null && changes.Length==0 && Load() && await Task.Run(()=>Healthy(DirectoryPath)))
                return "Worker is up to date.";
            bool approved=changes.Length>0 && manual && approve(string.Join(", ",changes));
            if(changes.Length>0 && !approved){
                if(DirectoryPath!=null)return "Update cancelled. Current worker kept.";
                message="Using bundled worker. Click Check for updates to review changes.";
            }else{
                status("Downloading and verifying worker files...");
                var names=DirectoryPath==null?Files:changes;
                var bytes=await Task.WhenAll(names.Select(name=>Download(name,ids[name],approved)));
                for(int i=0;i<names.Length;i++)existing[names[i]]=bytes[i];
                data=existing;
                message=DirectoryPath==null?"Worker installed.":"Worker updated and tested.";
            }
        }catch(Exception ex){
            if(DirectoryPath!=null)throw;
            message="Using bundled worker. Update check failed: "+ex.GetBaseException().Message;
        }
        status("Installing worker dependencies with npm. The first setup may take a minute...");
        DirectoryPath=await Task.Run(()=>Install(data));
        return message;
    }

    string Install(Dictionary<string,byte[]> data){
        var id=Fingerprint(data)+"-"+Guid.NewGuid().ToString("N").Substring(0,8);
        var path=Path.Combine(root,id);
        Directory.CreateDirectory(path);
        try {
            foreach(var file in data)File.WriteAllBytes(Path.Combine(path,file.Key),file.Value);
            var node=FindNode();
            var npm=Path.Combine(Path.GetDirectoryName(node),"node_modules","npm","bin","npm-cli.js");
            if(!File.Exists(npm))throw new FileNotFoundException("Install Node.js LTS with npm, then click Check for updates.");
            RunNode(node,path,"\""+npm+"\" ci --ignore-scripts --no-audit --no-fund --prefer-offline",180000);
            if(!Healthy(path))throw new InvalidDataException("Worker startup test failed. Check Node.js and try again.");
            var temp=pointer+"."+id+".tmp";
            File.WriteAllText(temp,id);
            if(File.Exists(pointer))File.Replace(temp,pointer,null);
            else File.Move(temp,pointer);
            return path;
        }catch{
            try{Directory.Delete(path,true);}catch(IOException){}catch(UnauthorizedAccessException){}
            throw;
        }
    }

    public static string FindNode(){
        foreach(var folder in (Environment.GetEnvironmentVariable("PATH")??"").Split(';')){
            var dir=folder.Trim().Trim('"');
            if(!Path.IsPathRooted(dir))continue;
            var file=Path.Combine(dir,"node.exe");
            if(File.Exists(file))return file;
        }
        throw new FileNotFoundException("Install Node.js LTS with npm, then reopen Obfuscator.");
    }
    static bool Healthy(string path){
        try{return RunNode(FindNode(),path,"worker.cjs --ready",30000).Trim()=="ready";}
        catch(InvalidOperationException){return false;}
    }
    static string RunNode(string node,string path,string arguments,int timeout){
        using(var proc=Process.Start(new ProcessStartInfo(node,arguments){
            WorkingDirectory=path,UseShellExecute=false,CreateNoWindow=true,
            RedirectStandardInput=true,RedirectStandardOutput=true,RedirectStandardError=true
        })){
            proc.StandardInput.Close();
            var output=proc.StandardOutput.ReadToEndAsync();
            var error=proc.StandardError.ReadToEndAsync();
            if(!proc.WaitForExit(timeout)){
                proc.Kill();
                throw new TimeoutException("Worker setup timed out. Check your connection and retry.");
            }
            if(proc.ExitCode!=0){
                var lines=error.Result.Split(new[]{'\r','\n'},StringSplitOptions.RemoveEmptyEntries);
                throw new InvalidOperationException("Worker setup failed. "+string.Join(" ",lines.Take(3)));
            }
            return output.Result;
        }
    }
}
