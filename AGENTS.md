# Working on OpenLab4All.Foundation.Data

## Scope

- Read the [integration guide](source/OpenLab4All.Foundation.Data/USAGE.md) and [relevant tests](source/OpenLab4All.Foundation.Data.Tests) before changing a contract. Work in the independent Data repository. Preserve existing edits, two-space C# indentation and file encodings.
- Target .NET Standard 2.1 with nullable analysis for the library and .NET 10 for tests. Keep database drivers, SQL dialects and connection configuration in provider or application projects.

## Contracts

- Preserve native parameter identity, binding order, direction, size, precision and scale. Callers may need output values. Do not share mutable parameters between concurrent executions.
- Check `Success` before consuming `Data`. Keep the severity, message and original exception when transforming Core results. Propagate requested cancellation. Never automatically retry a write or a transaction completion.
- Keep a missing row, database NULL, zero and failure distinct. Preserve empty tables and result order. Test mapper cardinality for zero, one and multiple rows.
- The executor owns the connections and readers it creates. A transaction uses one connection until disposal. A standalone loader borrows the reader. Keep connection strings, parameter values and credentials out of diagnostic messages.

## Documentation and verification

- Write XML API comments and library messages in English. Maintain equivalent English and Spanish README and USAGE pairs. Use relative repository links and absolute links in the package READMEs.
- Run the Release build and tests in the [repository README](README.md). Use in-memory readers and provider doubles for the common contracts. Distinguish these tests from integration runs against a real provider.
- Verify the package contains both README files, both USAGE files, the icon, the library and the matching IntelliSense XML. Check the examples against the package before release. Publishing requires a separate request.
