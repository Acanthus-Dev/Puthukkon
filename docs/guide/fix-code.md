# Fix code

Some rules come with an automatic fix. The others are hints: they explain the modern replacement, and you make the change yourself. Each rule page says which kind it is.

## In the editor

Put the cursor on the finding and open the light bulb menu. You can fix one finding, or all findings of that rule in the document, project or solution.

When a rule has a fix but cannot apply it safely to your code, there is no light bulb, and the message gives the reason:

```
(no automatic fix: a record would compare by value)
```

If the modern API needs a package that the project does not have, the message names the package to add.

## In a whole solution

Preview the changes first:

```bash
puthukkon fix MySolution.sln --rules guards --dry-run
```

This prints a diff and changes nothing. For example:

```diff
-        if (port == null)
-        {
-            throw new ArgumentNullException(nameof(port));
-        }
+        ArgumentNullException.ThrowIfNull(port);
```

Then apply them:

```bash
puthukkon fix MySolution.sln --rules guards
```

`--rules` is required, so nothing is fixed that you did not ask for. It takes rule IDs, categories or both, such as `PTK001,guards`.

## What protects your code

1. The tool stops if git has uncommitted changes, so that you can review and undo its work. Untracked files count too, such as a report folder that is not in `.gitignore`. `--allow-dirty` turns this check off.
2. It works out every change before it writes the first file.
3. It builds the solution afterwards. If a project no longer builds, its files are rolled back and the tool ends with exit code 4.

A build does not prove that the program behaves the same. Review the diff and run your tests.

## Work in small steps

- Fix one rule or category for each commit.
- `--max-files 20` changes only the first 20 files.
- `--interactive` shows each file's diff and asks before changing it.
- `--project` and `--exclude` limit where the tool looks.
