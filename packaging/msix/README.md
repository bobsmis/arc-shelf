# MSIX packaging

This folder contains the manifest template used by `scripts/package-msix.ps1`.

The generated package is unsigned by default:

```text
dist\msix\ArcShelf-WinUI-win-x64.msix
```

For installation on Windows, the MSIX must be signed with a trusted certificate. The script validates package creation with `makeappx`; certificate creation/signing is intentionally separate so release signing policy can be chosen explicitly.
