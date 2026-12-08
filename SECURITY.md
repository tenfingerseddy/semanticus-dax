# Security Policy

## Supported versions

| Version | Supported |
| ------- | --------- |
| 1.x     | Yes       |

## Reporting a vulnerability

`Semanticus.Dax` parses untrusted DAX strings in memory and does not perform network or file I/O. If you find a denial-of-service issue (such as unbounded recursion, quadratic backtracking, or an unhandled exception on crafted input) or any other security bug, please report it privately before opening a public issue.

1. Use GitHub's private vulnerability reporting on this repository, or contact security via [semanticus.com.au](https://semanticus.com.au).
2. Include a minimal DAX input that reproduces the problem and the version of `Semanticus.Dax` you tested.
3. We aim to acknowledge reports within 5 business days and ship a fix promptly.
