# Security

## Report a vulnerability

Please do not open a public issue. Use **Security → Report a vulnerability** in this GitHub repository.

## What Puthukkon does on your machine

- The analyzers read source code through the compiler. The only other file they see is `puthukkon.json`, which the compiler passes to them. They do not use the network or environment variables, and there is no telemetry.
- The CLI opens your solution with MSBuild. Like `dotnet build`, that runs the build logic of the solution, so only scan code you would also build.
- `puthukkon fix` writes to source files, then runs a build. It stops when git has uncommitted changes, unless `--allow-dirty` is given.
- `puthukkon init --add-package` runs `dotnet add package`, which uses your configured NuGet feeds.

The strong-name key in `eng/` is public on purpose. A strong name is an identity, not a proof of origin.

PTK061 (concatenated SQL) and similar rules help to find risky code. They are no replacement for a security review.
