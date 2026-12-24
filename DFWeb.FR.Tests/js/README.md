# JavaScript unit tests

Jest + jsdom tests for `DFWeb.FR.BootStrap/wwwroot/js/site.js` (Node 22+).

```bash
cd DFWeb.FR.Tests/js
npm ci
npm test                  # run tests
npm test -- --coverage    # run with coverage (writes coverage/cobertura-coverage.xml)
```

The Cobertura report is merged with the .NET reports by ReportGenerator in CI.
