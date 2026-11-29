namespace Hrot.Training.Hosting;

/// <summary>
/// ⭐ §24 ED-1 — ONE training service per host that owns it (the editor): the store at <c>&lt;nas&gt;/training</c>, an adjustable clock, the embedded
/// service and the two catalogues (empty until CE-4725 / CE-4730 fill them). The debug routes and the coming station flow (CE-4726) share this object.
/// </summary>
public sealed class TrainingHost
{
    public string NasRoot { get; }
    public JsonFolderTrainingStore Store { get; }
    public AdjustableTrainingClock Clock { get; }
    public InMemoryStepCatalog Steps { get; }
    public InMemoryStationCatalog Stations { get; }
    public TrainingService Core { get; }
    public EmbeddedTrainingService Service { get; }

    private TrainingHost(string nasRoot, TrainingServiceOptions? options)
    {
        NasRoot = nasRoot;
        Clock = new AdjustableTrainingClock();
        Store = new JsonFolderTrainingStore(Path.Combine(nasRoot, "training"), Clock);
        Steps = new InMemoryStepCatalog();
        Stations = new InMemoryStationCatalog();
        Core = new TrainingService(Store, Steps, Stations, Clock, options);
        Service = new EmbeddedTrainingService(Core);
    }

    /// <summary>Builds the host over a NAS root. Pure construction: nothing is read or written until the first call.</summary>
    public static TrainingHost ForNas(string nasRoot, TrainingServiceOptions? options = null)
    {
        if (string.IsNullOrWhiteSpace(nasRoot)) throw new ArgumentException("A NAS root is required.", nameof(nasRoot));
        return new TrainingHost(nasRoot, options);
    }
}
