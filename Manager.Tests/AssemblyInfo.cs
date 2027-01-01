using Xunit;

// The managers, the log and the settings are static, as in the game. Tests that run at the same time would see each other's state.
[assembly: CollectionBehavior(DisableTestParallelization = true)]
