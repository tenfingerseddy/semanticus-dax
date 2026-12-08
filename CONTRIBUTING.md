# Contributing to Semanticus.Dax

Contributions, bug reports, and grammar edge cases are welcome.

## Scope

Keep changes focused on the lexical and syntactic layer: lexer, parser, syntax nodes, visitors, rewriters, and diagnostics. Semantic binding, type inference, and model evaluation are out of scope for this package.

## Before opening a pull request

1. Start bug fixes with a failing unit test that reproduces the DAX input.
2. Preserve the lossless invariant (`tree.Root.ToFullString() == source`) and full error recovery on invalid input.
3. Keep zero external dependencies in `src/Semanticus.Dax/Semanticus.Dax.csproj`.
4. Run the full build and test suite with zero warnings:

```bash
dotnet build Semanticus.Dax.sln -c Release
dotnet test Semanticus.Dax.sln -c Release --no-build
```

## Licensing

By submitting a contribution, you agree that your work is licensed under the repository's [MIT License](LICENSE).
