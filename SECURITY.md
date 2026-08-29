# Security Policy

## Supported versions

Security fixes are provided for the latest released version of SnipTrans.

## Reporting a vulnerability

Please do not open a public Issue for a vulnerability that could expose user data, credentials, or arbitrary code execution. Use GitHub's private vulnerability reporting feature for this repository and include:

- A concise description and impact assessment
- Reproduction steps or a proof of concept
- Affected Windows and SnipTrans versions
- Any suggested mitigation

You should receive an initial acknowledgement within seven days. Please allow time for a fix before public disclosure.

## Credential handling

SnipTrans protects configured API secrets with Windows DPAPI using the current-user scope. This prevents plaintext storage but does not protect secrets from malware already running as the same Windows user. Never commit real credentials to the repository or attach them to Issues.

Online translation providers receive recognized text. Users are responsible for choosing a provider appropriate for the sensitivity and compliance requirements of their content.
