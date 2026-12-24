// PlatformServices belongs to the whole process, and every ViewModelWorld points
// it at its own folder: two classes at once would write in each other's.
[assembly: CollectionBehavior(DisableTestParallelization = true)]
