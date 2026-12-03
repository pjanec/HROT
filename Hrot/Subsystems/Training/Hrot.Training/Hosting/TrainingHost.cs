namespace Hrot.Training.Hosting;

/// <summary>
/// ⭐ §24 ED-1 — ONE training service per host that owns it (the editor): the store at <c>&lt;nas&gt;/training</c>, an adjustable clock, the embedded
/// service and the two catalogues (the step catalogue reads scenario headers, CE-4725; the stations one is empty until CE-4730). The debug routes and the coming station flow (CE-4726) share this object.
/// </summary>
public sealed class TrainingHost
{
    public string NasRoot { get; }
    /// <summary>⭐ CE-4725 part 2 — where the <c>scenarios/</c> and <c>macros/</c> the header catalogue reads live (a verify run's temp host: the REAL content).</summary>
    public string ContentRoot { get; }
    public JsonFolderTrainingStore Store { get; }
    public AdjustableTrainingClock Clock { get; }
    /// <summary>⭐ CE-4791 — the service's id source: random, or a sequence for a deterministic (verify) run.</summary>
    public AdjustableTrainingIds Ids { get; }
    /// <summary>The in-memory fallback of the composite (rails add steps here); empty on a real host — the navigation scenarios' headers answer (§27 HB-4, CE-4725 part 2).</summary>
    public InMemoryStepCatalog Steps { get; }
    /// <summary>⭐ §27 HB-3 — the step catalogue read from the NAS scenarios and macros headers.</summary>
    public HeaderStepCatalog Headers { get; }
    /// <summary>What the service asks: <see cref="Headers"/> first, <see cref="Steps"/> as the fallback (§27 HB-4).</summary>
    public CompositeStepCatalog Catalogue { get; }
    /// <summary>⭐ CE-4730 — the stations and replicas the service reads: what is ADDED here (rails, a grammar), over the installer's files (<see cref="Equipment"/>).</summary>
    public InMemoryStationCatalog Stations { get; }
    /// <summary>⭐ CE-4730 — the installer's files beneath <see cref="Stations"/> (the editor passes a <c>FileStationCatalog</c>); null = none.</summary>
    public IStationCatalog? Equipment { get; }
    /// <summary>⭐ CE-4730 (stations §23 RS-2 / RS-3) — what this host's station side has HEARD (the fake replica feeds it; the real adapter when built); null = the host has no sighting source (a non-virtual replica is then not seen).</summary>
    public ReplicaSightings? Sightings { get; }
    public TrainingService Core { get; }
    public EmbeddedTrainingService Service { get; }
    /// <summary>⭐ CE-4727 MR-2 — <see cref="Service"/> behind an <see cref="OfflineSwitch"/>: what the station flow's spool sits on (a scenario flips it).</summary>
    public OfflineSwitch Link { get; }

    private TrainingHost(string nasRoot, TrainingServiceOptions? options, IStationCatalog? stations, string? contentRoot, ReplicaSightings? sightings)
    {
        Sightings = sightings;
        NasRoot = nasRoot;
        Clock = new AdjustableTrainingClock();
        Ids = new AdjustableTrainingIds();
        Store = new JsonFolderTrainingStore(Path.Combine(nasRoot, "training"), Clock);
        Steps = new InMemoryStepCatalog();
        ContentRoot = contentRoot ?? nasRoot;
        Headers = new HeaderStepCatalog(Path.Combine(ContentRoot, "scenarios"), Path.Combine(ContentRoot, "macros"), StepScenario, StepEpisode);
        Catalogue = new CompositeStepCatalog(Headers, Steps);
        Equipment = stations;
        Stations = new InMemoryStationCatalog(stations);
        Core = new TrainingService(Store, Catalogue, Stations, Clock, options, Ids, sightings);   // ⭐ CE-4730 RS-3 — the host that HAS the sightings passes them
        Service = new EmbeddedTrainingService(Core);
        Link = new OfflineSwitch(Service);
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

    /// <summary>⭐ CE-4776 — (plan, step) → the course macro path of an EPISODE step (<c>run.episode</c>); null for any other.</summary>
    private string? StepEpisode(string plan, string step)
    {
        var p = Store.Plan(plan);
        if (!p.Ok) return null;
        foreach (var part in p.Value!.Parts)
            foreach (var st in part.Steps)
                if (st.Id == step) return st.Run?.Episode;
        return null;
    }

    /// <summary>Builds the host over a NAS root. Pure construction: nothing is read or written until the first call.</summary>
    /// <param name="contentRoot">⭐ CE-4725 part 2 — where the <c>scenarios/</c> and <c>macros/</c> the header catalogue reads live (default: <paramref name="nasRoot"/>); a verify run's temp host reads the REAL content.</param>
    /// <param name="sightings">⭐ CE-4730 (stations §23 RS-3) — the replicas this host's station side has heard; null = none (a non-virtual replica is not seen).</param>
    /// <param name="stations">⭐ CE-4730 — the station catalogue (the editor passes a <c>FileStationCatalog</c> over the NAS's <c>stations.json</c> / <c>replicas.json</c>); null = empty.</param>
    public static TrainingHost ForNas(string nasRoot, TrainingServiceOptions? options = null, IStationCatalog? stations = null, string? contentRoot = null, ReplicaSightings? sightings = null)
    {
        if (string.IsNullOrWhiteSpace(nasRoot)) throw new ArgumentException("A NAS root is required.", nameof(nasRoot));
        return new TrainingHost(nasRoot, options, stations, contentRoot, sightings);
    }
}
