# Security Policy

## Supported Versions

Security fixes are backported only to the current major release line:

| Version | Supported |
| ------- | --------- |
| `5.x`   | Yes       |
| `< 5.0` | No        |

## Reporting a Vulnerability

Please **do not** report security vulnerabilities through public GitHub issues, discussions, or pull requests.

Instead, submit a private report via [GitHub Private Vulnerability Reporting](https://github.com/GeWuYou/GFramework/security/advisories/new).

Please include as much of the following as possible:

- Affected NuGet package(s) and version(s) (for example, `GeWuYou.GFramework.Game.Yaml` `5.3.1`)
- Steps to reproduce or a minimal proof of concept
- Expected security impact (for example, crash/DoS, arbitrary file access, unsafe deserialization, or mod sandbox bypass)
- Any suggested fix or mitigation

## Response Timeline

- **Acknowledgement**: within 72 hours
- **Initial triage and assessment**: within 7 days
- **Fix and disclosure**: we will coordinate a patch release (NuGet + GitHub Security Advisory) and credit reporters who wish to be acknowledged once a fix is published

## Scope

In scope: all NuGet packages, source generators, analyzers, and tooling published from `GeWuYou/GFramework` (including YAML/schema parsing, content-pack/modding loaders, networking, serialization, and storage utilities).

Out of scope: downstream game repositories, unsupported `< 5.0` releases, and issues requiring local code execution already granted by an explicitly approved code mod.
