using Xunit.Sdk;
using Xunit.v3;

// The two modes start real servers against the same database and, when a scenario
// fails, write their received files side by side. Running them one at a time keeps a
// failure readable.
[assembly: Parallelization(Mode = ParallelMode.None)]
