# 1025. A sample file declares the types its snippets show, and every other type has a file of its own

- **Status:** Accepted
- **Date:** 2026-12-14
- **Deciders:** NCode Group
- **Amends:** 1007

## Context

[ADR-1007](1007-every-csharp-sample-in-the-readmes-and-on-the-site-is-a-compiled-test.md) decision 1 puts a README
sample of type declarations in `tests/NCode.Registration.Tests/ReadmeSamples/`, in the namespace `ReadmeSamples`, and
decision 2 puts a page's samples in one file named for the page, with a sample of type declarations beside its class;
neither says how many types a file declares. `.github/instructions/csharp.instructions.md` says one type per file and
no nested types, and `.github/instructions/csharp-tests.instructions.md` says a stub, fake or sample type that one
test file needs is a `private sealed` nested type in that file. A sample's region shows its types as a reader declares
them, and a key is defined once, in one place (ADR-1007 decision 4), so a sample that shows several types, such as
the README quick start's five, can't split them across files, and a nested type can't show them as a reader writes
them.

## Decision

**A file in `tests/NCode.Registration.Tests/ReadmeSamples/` or `tests/NCode.Registration.Site.Tests/` declares the
type it is named for, if any, and each type its `// begin-snippet:` regions show; every other type a sample uses is a
top-level type in a file of its own, named for it, in the same folder and namespace.**

1. A README sample's type is a top-level type in `ReadmeSamples/`, in the namespace `ReadmeSamples`, never a type
   nested in `ReadmeSamplesTests`, whatever `.github/instructions/csharp-tests.instructions.md` says of a test file's
   sample type.
2. A type that a README sample's statements use and no region shows, such as `IGreeter`, `PlainGreeter` and
   `LoudGreeter`, which the `SeveralImplementations` sample registers, has a file of its own in `ReadmeSamples/`.
3. `ReadmeSamples/QuickStart.cs` is named for no type and declares the five types its `QuickStart` region shows:
   `ClockLibrary`, `GreetingLibrary`, `GreetingOptions`, `ClockLibraryRegistration` and
   `GreetingLibraryRegistration`.
4. A site-sample file, such as `Guides/RequireAnotherLibrarySamples.cs`, declares the class it is named for and each
   type its regions show; a type that no region shows, such as `AuditLog`, has a file of its own in the page's
   folder, `Guides/AuditLog.cs`, in that folder's namespace, `SiteSamples.Guides`.
5. `AGENTS.md`'s Conventions state this exception to the one-type-per-file rule, and the template-owned instruction
   files stay as they are.

## Options considered

- **Each type in a file of its own, the quick start's included.** Rejected: the quick start's region is the whole
  file a reader copies, and a key is defined once, so its five types can't be split across files.
- **A sample's types as `private sealed` types nested in its test class**, as the template's test conventions say of
  a test file's sample type. Rejected: the region would show a private, nested type that a reader doesn't write, and
  ADR-1007 decision 1 puts a README sample's type declarations in `ReadmeSamples/`.
- **Every type a sample uses in the sample's file.** Rejected: a type no region shows gains nothing from sharing a
  file, and a reader of the tests finds it by its file name.
- **A sample file declares the types its regions show, and every other type has a file of its own** (chosen).

## Consequences

- A reader of a README or a page sees a sample's types together, as its one key shows them.
- A sample type that a region shows goes in that region's file; one that no region shows gets a file of its own.
- Smell: a file under `ReadmeSamples/` or `tests/NCode.Registration.Site.Tests/` that declares a type it isn't named
  for and no region of it shows, or a README sample's type nested in `ReadmeSamplesTests`.

## References

- [ADR-1007](1007-every-csharp-sample-in-the-readmes-and-on-the-site-is-a-compiled-test.md): the samples.
- `AGENTS.md`'s Conventions, `tests/NCode.Registration.Tests/ReadmeSamples/`,
  `tests/NCode.Registration.Site.Tests/Guides/`.
- [#53](https://github.com/NCodeGroup/Registration/issues/53): the issue that asked for this record.
- [#58](https://github.com/NCodeGroup/Registration/issues/58): the issue that recorded the exception in `AGENTS.md`.
