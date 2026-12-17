## [1.0.0] - 16/06/2025
### First Release
- Created Package

## [1.0.1] - 16/06/2025
## Minor Improvements
- Added Gizmos for MonoBehaviour classes

## [1.1.0] - 19/06/2026
## Console Added
- Added a ready-to-go Console using UI Toolkit
- Added a set of ready-to-go fonts for the Console
- Added a few new tests for the Tokenizer and Binder

## [1.1.1] - 20/02/2026
## Bug Fixes and removed debug messages
- Removed some debug messages from the console
- Fixed a bug in the Command Binder that was causing speech marks to be included in string tokens after binding
- Included a copy of UnityDefaultThemes in the package so that the console would render correctly once imported to another project

## [1.2.1] - 20/02/2026
## Console feature update
- Fixed some layout issues with the Console
- Added a scroll bar which appears when the console exceeds a maximum size
- Made it so the console correctly scrolls all the way to the bottom when a new message is added
- Added a command history to the Console. Using the up and down arrow keys allows scrolling through history to quickly copy commands

## [1.3.1] - 20/02/2026
## extOSC feature update
- Added support for commands over OSC using the extOSC plugin (https://assetstore.unity.com/packages/tools/input-management/extosc-open-sound-control-72005)
- Added support for VContainer Dependency Injection if package is installed

## [1.4.1] - 05/06/2026
- Added support for commands at launch time and commands on input triggers. These input triggers can be supplied to the Input handler via a new public IInputProvider interface
- Improved the IOutput interface so that rather than receiving a raw, preprocessed string, a Log object is provided instead. This allows custom loggers to add their own formatting if desired

## [1.5.1] - 08/06/2026
- Added prebuilt lifetime scope for easy setup in any project
- Improved editor tools for setting up components

## [1.5.3] - 08/06/2026
- Added InputBlocker so that the UI being open can prevent commands from being triggered
- Bug Fixes

## [1.6.0] - 08/06/2026
- Added first of many built in commands to add utility to command list

## [1.7.1] - 02/07/2026
- Split Logging into a separate Asmdef
- Created static LogDispatch class so that non-command operations can still log to the console

## [1.8.4] - 07/09/2026
- Removed ILogDispatcher as an argument from command function specification in favour of using the static class LogDispatch

## [1.9.0] - 08/09/2026
- Removed conditional dependency on VContainer, now a required dependency

## [1.9.1] - 10/09/2026
- Fixed an issue causing UI panels to render in wrong order

## [1.9.2] - 18/09/2026
- Fixed a Console bug causing backtick ` to sometimes appear at beginning of text input
- Fixed a Console bug causing output logs not to scroll to the bottom
- Added timestamps to logs
- improved console formatting

## [1.9.3] - 22/09/2026
- Fixed <color=pink> tag on console in favour of <color=magenta>

## [1.9.4] - 25/09/2026
- Fixed console text scaling on smaller res screens

## [1.9.5] - 25/09/2026
- Removed Prefabs causing uneccesary errors to appear on first import

## [1.9.6] - 28/09/2026
- Fixed a bug causing the console to still handle input events even when the input field wasn't selected

## [1.9.7] - 30/09/2026
- Set picking mode to ignore when console panel is closed to avoid blocking other raycasts

## [1.9.8] - 30/09/2026
- Actually fixed console blocking raycasts

## [1.9.10] - 02/10/2026
- Fixed console bug causing it to drop the first character input

## [1.9.11] - 08/10/2026
- Added a log filter to the console

## [1.9.12] - 12/10/2026
- Removed scripts Lifetime Scope

## [1.9.13] - 13/10/2026
- Extended the implementation of the command registry to allow registration of preconstructed ICommandEntry objects

## [1.9.15] - 15/10/2026
- Fixed negative positional numbers being interpreted as flags, causing optional arguments to fall back to their defaults.
- Supports negative integers, decimals and scientific notation while preserving named arguments and nonnumeric flags/shorthands. Negative numeric tokens are now reserved for values rather than numeric flag names.
- Added regression tests for negative coordinates, quoted and named values, and mixed flags under different cultures.

## [1.9.16] - 16/10/2026
- Fixed JSON array argument binding by wrapping arrays internally before Unity deserialization, supporting one-dimensional arrays of Unity-serializable elements without changing command syntax or public APIs.
- Added regression coverage for multiline arrays of choice objects, empty arrays, and non-array input.
- Added escaped quote and backslash handling in quoted command strings and JSON tokenization; JSON escapes are preserved for deserialization.


## [1.10.0] - 17/11/2026
- Added `CommandSchema.WithSensitiveArguments()` and `SensitiveArguments` metadata so commands such as kiosk provisioning can mark their inputs as confidential.
- Added `CommandPrivacy` detection for sensitive commands, including case variations, malformed arguments and nested command text. The console excludes these inputs from command history; input remains visible while typing.
- Sanitized compilation and execution error output for sensitive commands across CommandHandler entry points, avoiding disclosure of arguments through exception messages. Ordinary commands retain diagnostic error details.
- Added regression tests for sensitive-input detection, redaction, ordinary diagnostics and unchanged token binding, plus the required UniTask test-assembly reference.

## [1.11.0] - 17/12/2026
- Added CommandSchema.WithLocalOnly() and LocalOnly metadata. Local console execution remains available; remote execution rejects marked commands before argument binding and checks the marker again at execution.
- Added IRemoteCommandHandler.TryPushRemoteCommand for network receivers without changing existing ICommandHandler implementations. OSC now uses this guarded entry point and fails closed for handlers without remote support.
- Preserve remote origin through runRepeated so nested commands cannot bypass local-only restrictions. Unknown or malformed remote commands fail closed and rejection messages never include their arguments.
- Added local/remote, case-insensitive, malformed-input, nested-command and execution-time regression checks.


## [1.11.1] - 17/12/2026
- Tiny log ordering fix on remote command acceptance