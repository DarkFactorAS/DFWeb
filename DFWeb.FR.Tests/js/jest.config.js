const path = require('path');

module.exports = {
  rootDir: path.resolve(__dirname, '../..'),
  roots: ['<rootDir>/DFWeb.FR.Tests/js', '<rootDir>/DFWeb.FR.BootStrap/wwwroot/js'],
  testEnvironment: require.resolve('jest-environment-jsdom'),
  collectCoverageFrom: ['<rootDir>/DFWeb.FR.BootStrap/wwwroot/js/site.js'],
  coverageProvider: 'v8',
  coverageDirectory: '<rootDir>/DFWeb.FR.Tests/js/coverage',
  coverageReporters: ['text', 'text-summary', 'cobertura', 'lcov'],
};
