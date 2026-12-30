const low = {
  compact: true,
  identifierNamesGenerator: 'hexadecimal',
  renameGlobals: false,
  stringArray: true,
  stringArrayThreshold: 0.5
};

const medium = {
  ...low,
  stringArrayThreshold: 0.75,
  stringArrayEncoding: ['base64'],
  stringArrayRotate: true,
  stringArrayShuffle: true,
  splitStrings: true,
  splitStringsChunkLength: 8,
  controlFlowFlattening: true,
  controlFlowFlatteningThreshold: 0.4,
  numbersToExpressions: true,
  simplify: true
};

const high = {
  ...medium,
  stringArrayThreshold: 1,
  stringArrayEncoding: ['rc4'],
  stringArrayWrappersCount: 2,
  stringArrayWrappersType: 'function',
  controlFlowFlatteningThreshold: 0.75,
  deadCodeInjection: true,
  deadCodeInjectionThreshold: 0.3,
  transformObjectKeys: true
};

const extreme = {
  ...high,
  controlFlowFlatteningThreshold: 1,
  deadCodeInjectionThreshold: 0.6,
  splitStringsChunkLength: 4,
  stringArrayWrappersCount: 5,
  stringArrayWrappersChainedCalls: true,
  selfDefending: true,
  debugProtection: true,
  unicodeEscapeSequence: true
};

// Strong string and name hiding, without the transforms that slow code down most
const recommended = {
  ...low,
  stringArrayThreshold: 0.8,
  stringArrayEncoding: ['base64'],
  stringArrayRotate: true,
  stringArrayShuffle: true,
  splitStrings: true,
  splitStringsChunkLength: 10,
  numbersToExpressions: true,
  transformObjectKeys: true,
  controlFlowFlattening: false,
  deadCodeInjection: false,
  simplify: true
};

module.exports = { low, recommended, medium, high, extreme };
