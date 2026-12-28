using Xunit;

// The language of the program is one for the whole process: a test that puts it
// in another language would change the texts another one is reading.
[assembly: CollectionBehavior(DisableTestParallelization = true)]
