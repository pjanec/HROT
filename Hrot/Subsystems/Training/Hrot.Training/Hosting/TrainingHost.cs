namespace Hrot.Training.Hosting;

/// <summary>
/// ⭐ §24 ED-1 — ONE training service per host that owns it (the editor): the store at <c>&lt;nas&gt;/training</c>, an adjustable clock, the embedded
/// service and the two catalogues (the step catalogue reads scenario headers, CE-4725; the stations one is empty until CE-4730). The debug routes and the coming station flow (CE-4726) share this object.
/// </summary>
public sealed class TrainingHost
{
    public string NasRoot { get; }
    public JsonFolderTrainingStore Store { get; }
    public AdjustableTrainingClock Clock { get; }
    /// <summary>The TEMPORARY dev catalogue (<see cref="UseDevCatalogue"/>) — the composite's fallback, removed with the navigation scenarios (§27 HB-4).</summary>
    public InMemoryStepCatalog Steps { get; }
    /// <summary>⭐ §27 HB-3 — the step catalogue read from the NAS scenarios and macros headers.</summary>
    public HeaderStepCatalog Headers { get; }
    /// <summary>What the service asks: <see cref="Headers"/> first, <see cref="Steps"/> as the fallback (§27 HB-4).</summary>
    public CompositeStepCatalog Catalogue { get; }
    /// <summary>⭐ CE-4730 — the stations and replicas the service reads: what is ADDED here (rails, a grammar), over the installer's files (<see cref="Equipment"/>).</summary>
    public InMemoryStationCatalog Stations { get; }
    /// <summary>⭐ CE-4730 — the installer's files beneath <see cref="Stations"/> (the editor passes a <c>FileStationCatalog</c>); null = none.</summary>
    public IStationCatalog? Equipment { get; }
    public TrainingService Core { get; }
    public EmbeddedTrainingService Service { get; }

    private TrainingHost(string nasRoot, TrainingServiceOptions? options, IStationCatalog? stations)
    {
        NasRoot = nasRoot;
        Clock = new AdjustableTrainingClock();
        Store = new JsonFolderTrainingStore(Path.Combine(nasRoot, "training"), Clock);
        Steps = new InMemoryStepCatalog();
        Headers = new HeaderStepCatalog(Path.Combine(nasRoot, "scenarios"), Path.Combine(nasRoot, "macros"), StepScenario);
        Catalogue = new CompositeStepCatalog(Headers, Steps);
        Equipment = stations;
        Stations = new InMemoryStationCatalog(stations);
        Core = new TrainingService(Store, Catalogue, Stations, Clock, options);
        Service = new EmbeddedTrainingService(Core);
    }

    /// <summary>(plan, step) → the step's scenario path from the plan in the store — the one thing the header catalogue cannot read from content (§27 HB-3).</summary>
    private string? StepScenario(string plan, string step)
    {
        var p = Store.Plan(plan);
        if (!p.Ok) return null;
        foreach (var part in p.Value!.Parts)
            foreach (var st in part.Steps)
                if (st.Id == step) return st.Run?.Scenario ?? st.Scenario;
        return null;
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
    /// <param name="stations">⭐ CE-4730 — the station catalogue (the editor passes a <c>FileStationCatalog</c> over the NAS's <c>stations.json</c> / <c>replicas.json</c>); null = empty.</param>
    public static TrainingHost ForNas(string nasRoot, TrainingServiceOptions? options = null, IStationCatalog? stations = null)
    {
        if (string.IsNullOrWhiteSpace(nasRoot)) throw new ArgumentException("A NAS root is required.", nameof(nasRoot));
        return new TrainingHost(nasRoot, options, stations);
    }
}
