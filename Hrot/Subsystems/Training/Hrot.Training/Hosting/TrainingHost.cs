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

    /// <summary>
    /// The DEV step catalogue (DESIGN_Training_Data_And_Rules §23 SV-7: "rails and the dev seed until CE-4725's header catalogue"): the four steps of the seeded
    /// <c>nav-basic</c> plan, so a host over the seeded NAS can answer its offers. CE-4725's reader of scenario headers replaces it.
    /// </summary>
    public TrainingHost UseDevCatalogue()
    {
        string[] skills = { "navigation.route", "navigation.pace", "navigation.discipline" };
        Steps.Add(new Contracts.StepInfo("nav-basic", "N-1", "navigation", 1, "training", skills))
             .Add(new Contracts.StepInfo("nav-basic", "N-2", "navigation", 1, "rehearsal", skills))
             .Add(new Contracts.StepInfo("nav-basic", "N-3", "navigation", 2, "training", skills))
             .Add(new Contracts.StepInfo("nav-basic", "N-4", "navigation", 2, "rehearsal", skills));
        return this;
    }

    /// <summary>Builds the host over a NAS root. Pure construction: nothing is read or written until the first call.</summary>
    public static TrainingHost ForNas(string nasRoot, TrainingServiceOptions? options = null)
    {
        if (string.IsNullOrWhiteSpace(nasRoot)) throw new ArgumentException("A NAS root is required.", nameof(nasRoot));
        return new TrainingHost(nasRoot, options);
    }
}
