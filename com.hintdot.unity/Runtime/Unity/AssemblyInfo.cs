using System.Runtime.CompilerServices;

/* The play-mode tests reach the internal pieces (ErrorHook, PendingCalls) directly. */
[assembly: InternalsVisibleTo("HintDot.Unity.Tests")]
