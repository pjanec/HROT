using System.Text.Json;
using Hrot.Training.Contracts;
using Xunit;

namespace Hrot.Training.Tests;

/// <summary>
/// ⭐⭐ CE-4730 (stations §8, §9, §17, §19; data-and-rules §23 IStationCatalog) — the EQUIPMENT files: <c>stations.json</c> and <c>equipment/replicas.json</c>
/// load into ONE catalogue (by station id, by cluster node, by replica tag) and are VALIDATED together at load time; every rule refuses with a sentence naming
/// the file, the row and the field. The repo's dev files (<c>training/</c>) are valid and round-trip byte-identical (<c>SeedRails.Seed_RepoTreeIsValid</c>).
/// </summary>
public sealed class EquipmentRails
{
    // the design's own examples (§8, §9 without TST-12's dropped kit, §17's cabin)
    private const string StationsJson = """
        { "schemaVersion": 1, "stations": [
          { "id": "lane-3-pc", "name": "Range — Lane 3", "node": "lane-3-pc", "active": true, "modes": ["selfTraining", "instructorLed"],
            "spawns": { "ranges/flat-range": "@Lane3FP" }, "trackerHub": { "driver": "vive-lighthouse", "endpoint": "localhost:7000" },
            "trackerCalibration": { "originM": [0.12, -0.04, 0.0], "headingDeg": 1.5, "scale": 1.0 },
            "rack": ["R-0417"], "checkIn": { "screen": true, "external": ["armoury-kiosk-1"], "maxTrainees": 1 }, "version": 3 },
          { "id": "desk-07", "name": "Training room — desk 7", "node": "desk-07", "active": true, "modes": ["selfTraining"],
            "spawns": {}, "trackerHub": null, "trackerCalibration": null, "rack": ["B-V01"], "checkIn": { "screen": true, "external": [], "maxTrainees": 1 }, "version": 1 },
          { "id": "cabin-2", "name": "Vehicle cabin 2", "kind": "cabin", "node": "cabin-2", "active": true, "modes": ["selfTraining", "instructorLed"],
            "vehicle": { "type": 122, "spawn": { "training/driving/convoy-route": "@Motorpool" } },
            "display": { "source": { "vehicleSeat": "Commander", "eye": "hatch" }, "channels": [ { "yawDeg": -60, "fovDeg": 60 }, { "yawDeg": 0, "fovDeg": 60 } ] },
            "positions": [ { "seat": 1, "vehicleSeat": "Driver", "hardware": { "type": "wheel-usb-hid" } },
                           { "seat": 2, "vehicleSeat": "Gunner", "hardware": { "type": "handles-usb-hid" } } ],
            "checkIn": { "screen": true, "external": ["ios-instructor"], "maxTrainees": 2 }, "version": 1 } ] }
        """;

    private const string ReplicasJson = """
        { "schemaVersion": 1, "replicas": [
          { "id": "R-0417", "name": "Rifle replica 17", "kind": "rifle", "deviceType": 650, "active": true,
            "tracker": { "id": "T-12", "hub": "vive-lighthouse" }, "calibration": { "sightHeightM": 0.065 },
            "driver": { "type": "replica-usb-hid", "inputs": { "button0": "Trigger", "switch0": { "element": "Mode", "positions": { "0": "Safe" } } } },
            "maintenance": null, "version": 4 },
          { "id": "B-V01", "name": "Binoculars (virtual)", "kind": "binoculars", "deviceType": 641, "active": true,
            "tracker": null, "calibration": null, "driver": { "type": "virtual" }, "maintenance": null, "version": 1 } ] }
        """;

    private static (StationsFile S, ReplicasFile R) Files(Func<string, string>? stations = null, Func<string, string>? replicas = null)
        => (TrainingJson.Deserialize<StationsFile>((stations ?? (x => x))(StationsJson))!, TrainingJson.Deserialize<ReplicasFile>((replicas ?? (x => x))(ReplicasJson))!);

    private static List<string> Errors(Func<string, string>? stations = null, Func<string, string>? replicas = null, Func<long, string, bool>? elements = null)
    {
        var (s, r) = Files(stations, replicas);
        return new EquipmentCatalog(s, r).Validate(elements);
    }

    /// <summary>The design's examples are VALID; the catalogue answers by station id, by cluster node, by replica tag; a cabin is a cabin; a virtual replica
    /// is virtual. 🔴 Mutation: the node index dropped ⇒ StationOfNode null ⇒ red.</summary>
    [Fact]
    public void TheDesignsExamples_LoadValid_AndTheCatalogueAnswersByIdNodeAndTag()
    {
        var (s, r) = Files();
        var c = new EquipmentCatalog(s, r);
        Assert.Empty(c.Validate((type, element) => true));
        Assert.Equal("Range — Lane 3", c.Station("lane-3-pc")!.Name);
        Assert.Equal("desk-07", c.StationOfNode("desk-07")!.Id);
        Assert.True(c.Station("cabin-2")!.IsCabin);
        Assert.Equal(2, c.Station("cabin-2")!.Positions!.Length);
        Assert.Equal(122L, c.Station("cabin-2")!.Vehicle!.Type);
        // ⭐ CE-4751 (devices §3v-C SV-3) — the cabin's shared display loads, and reaches the service's view of the station
        var display = c.ToStationDef("cabin-2")!.Display!;
        Assert.Equal(("Commander", "hatch", 2), (display.Source.VehicleSeat, display.Source.Eye, display.Channels.Length));
        Assert.Equal(-60d, display.Channels[0].YawDeg); Assert.Null(c.ToStationDef("desk-07")!.Display);
        Assert.Equal("@Lane3FP", c.Station("lane-3-pc")!.Spawns!["ranges/flat-range"]);
        Assert.Equal(650L, c.Replica("R-0417")!.DeviceType);
        Assert.True(c.Replica("B-V01")!.IsVirtual);
        Assert.False(c.Replica("R-0417")!.IsVirtual);
        Assert.Null(c.Station("nope")); Assert.Null(c.Replica("nope"));
    }

    /// <summary>Every load-time rule refuses with a sentence naming the file, the row and the field. 🔴 Mutation: any rule dropped ⇒ its row red.</summary>
    [Theory]
    [InlineData("dup-station", "station 'desk-07': the id is used twice")]
    [InlineData("dup-node", "node 'lane-3-pc' is already another station's")]
    [InlineData("rack", "rack names replica 'R-9999', which replicas.json does not list")]
    [InlineData("spawn", "is not a spawn point key (@Name)")]
    [InlineData("max", "checkIn.maxTrainees must be at least 1")]
    [InlineData("modes", "names no mode")]
    [InlineData("cabin-no-pos", "a cabin needs at least one position")]
    [InlineData("cabin-seat", "vehicle seat 'Driver' is taken by two positions")]
    [InlineData("cabin-max", "checkIn.maxTrainees 3 is more than its 2 position(s)")]
    [InlineData("not-cabin", "only a cabin (kind 'cabin') has a vehicle or positions")]
    [InlineData("schema", "stations.json: schemaVersion 2 is not supported (1)")]
    [InlineData("display-eye", "display.source.eye 'roof' is unknown (seat · hatch)")]
    [InlineData("display-fov", "display channel fov 200 is outside (0, 180)")]
    [InlineData("display-not-cabin", "only a cabin (kind 'cabin') has a display")]
    public void AStationsRule_RefusesWithItsSentence(string mutation, string expected)
    {
        string Mut(string j) => mutation switch
        {
            "dup-station" => j.Replace("\"id\": \"lane-3-pc\", \"name\": \"Range — Lane 3\", \"node\": \"lane-3-pc\"", "\"id\": \"desk-07\", \"name\": \"Range — Lane 3\", \"node\": \"lane-3-pc\""),
            "dup-node" => j.Replace("\"node\": \"desk-07\"", "\"node\": \"lane-3-pc\""),
            "rack" => j.Replace("\"rack\": [\"B-V01\"]", "\"rack\": [\"B-V01\", \"R-9999\"]"),
            "spawn" => j.Replace("\"@Lane3FP\"", "\"Lane3FP\""),
            "max" => j.Replace("\"external\": [], \"maxTrainees\": 1", "\"external\": [], \"maxTrainees\": 0"),
            "modes" => j.Replace("\"modes\": [\"selfTraining\"],", "\"modes\": [],"),
            "cabin-no-pos" => System.Text.RegularExpressions.Regex.Replace(j, @"""positions"": \[.*?\],\s*""checkIn""", "\"positions\": [], \"checkIn\"",
                                  System.Text.RegularExpressions.RegexOptions.Singleline).Replace("\"maxTrainees\": 2", "\"maxTrainees\": 1"),
            "cabin-seat" => j.Replace("\"vehicleSeat\": \"Gunner\"", "\"vehicleSeat\": \"Driver\""),
            "cabin-max" => j.Replace("\"maxTrainees\": 2", "\"maxTrainees\": 3"),
            "not-cabin" => j.Replace("\"rack\": [\"B-V01\"],", "\"rack\": [\"B-V01\"], \"positions\": [ { \"seat\": 1, \"vehicleSeat\": \"Driver\", \"hardware\": null } ],"),
            "schema" => j.Replace("{ \"schemaVersion\": 1, \"stations\"", "{ \"schemaVersion\": 2, \"stations\""),
            "display-eye" => j.Replace("\"eye\": \"hatch\"", "\"eye\": \"roof\""),
            "display-fov" => j.Replace("{ \"yawDeg\": 0, \"fovDeg\": 60 }", "{ \"yawDeg\": 0, \"fovDeg\": 200 }"),
            "display-not-cabin" => j.Replace("\"rack\": [\"B-V01\"],", "\"rack\": [\"B-V01\"], \"display\": { \"source\": { \"vehicleSeat\": \"Commander\", \"eye\": \"hatch\" }, \"channels\": [ { \"yawDeg\": 0, \"fovDeg\": 60 } ] },"),
            _ => j,
        };
        Assert.NotEqual(StationsJson, Mut(StationsJson));   // the mutation applied (anti-vacuity)
        var errors = Errors(stations: Mut);
        Assert.Contains(errors, x => x.Contains(expected, StringComparison.Ordinal));
    }

    /// <summary>The replicas' rules — and §9's "a channel naming an element the device type lacks is a load-time error" through the TKB answer the host gives.
    /// 🔴 Mutation: any rule dropped ⇒ its row red.</summary>
    [Theory]
    [InlineData("dup", "replica 'B-V01': the id is used twice")]
    [InlineData("device", "replica 'B-V01': has no deviceType")]
    [InlineData("virtual-tracker", "replica 'B-V01': a virtual replica has no tracker")]
    [InlineData("hw-no-tracker", "replica 'R-0417': a hardware replica needs its tracker")]
    [InlineData("no-driver", "replica 'B-V01': has no driver.type")]
    [InlineData("element", "driver.inputs.switch0 names element 'Mode', which device type 650 does not declare")]
    public void AReplicasRule_RefusesWithItsSentence(string mutation, string expected)
    {
        string Mut(string j) => mutation switch
        {
            "dup" => j.Replace("\"id\": \"R-0417\"", "\"id\": \"B-V01\""),
            "device" => j.Replace("\"deviceType\": 641", "\"deviceType\": 0"),
            "virtual-tracker" => j.Replace("\"tracker\": null, \"calibration\": null, \"driver\": { \"type\": \"virtual\" }", "\"tracker\": { \"id\": \"T-1\", \"hub\": \"h\" }, \"calibration\": null, \"driver\": { \"type\": \"virtual\" }"),
            "hw-no-tracker" => j.Replace("\"tracker\": { \"id\": \"T-12\", \"hub\": \"vive-lighthouse\" }", "\"tracker\": null"),
            "no-driver" => j.Replace("\"driver\": { \"type\": \"virtual\" }", "\"driver\": null"),
            _ => j,
        };
        Func<long, string, bool>? elements = mutation == "element" ? (type, element) => element == "Trigger" : null;
        if (mutation != "element") Assert.NotEqual(ReplicasJson, Mut(ReplicasJson));
        var errors = Errors(replicas: Mut, elements: elements);
        Assert.Contains(errors, x => x.Contains(expected, StringComparison.Ordinal));
    }

    /// <summary>⭐ ui (trainee §19a.3 RP-5, a cross-lane edit) — the catalogue's defs carry the T1 picker's list: <c>StationDef.Rack</c> is the row's rack, <c>ReplicaDef.Name</c> the row's name; a station with no rack has an EMPTY (never null) one.
    /// 🔴 Mutation: <c>ToStationDef</c> not passing <c>s.Rack</c> ⇒ the rack row red.</summary>
    [Fact]
    public void TheFileCatalogue_CarriesTheRack_AndTheReplicaNames()
    {
        var (st, rp) = Files();
        var catalog = new FileStationCatalog(new EquipmentCatalog(st, rp), _ => null);
        Assert.Equal(new[] { "B-V01" }, catalog.Station("desk-07")!.Rack);
        Assert.Equal("Binoculars (virtual)", catalog.Replica("B-V01")!.Name);
        Assert.NotNull(catalog.Station("lane-3-pc")!.Rack);
        Assert.Empty(new StationDef("x", true, "lane", Array.Empty<PositionDef>()).Rack);
        Assert.Null(new ReplicaDef("R", "rifle", 650, true).Name);
    }

    /// <summary>
    /// ⭐ The PRODUCTION catalogue feeds the REAL service (coordinator's NOTE: "your CE-4730 loader fills IStationCatalog"): the files' rows become the service's
    /// defs and it refuses from them — an unknown station, an inactive one, an unknown replica, an inactive replica (the scenarios tr-checkin-replica-* judge the
    /// same refusals once the grammar lands). A cabin's position seat station is <c>node | seat &lt;&lt; 16</c> (TST-17: node 20 seat 1 = 65556).
    /// 🔴 Mutation: ToReplicaDef dropping Active ⇒ ReplicaInactive red.
    /// </summary>
    [Fact]
    public void TheFileCatalogue_FeedsTheRealService_ItsRefusalsComeFromTheFiles()
    {
        var (st, rp) = Files(
            stations: j => j.Replace("\"id\": \"desk-07\", \"name\": \"Training room — desk 7\", \"node\": \"desk-07\", \"active\": true",
                                     "\"id\": \"desk-07\", \"name\": \"Training room — desk 7\", \"node\": \"desk-07\", \"active\": false"),
            replicas: j => j.Replace("\"deviceType\": 650, \"active\": true", "\"deviceType\": 650, \"active\": false"));
        var files = new EquipmentCatalog(st, rp);
        var catalog = new FileStationCatalog(files, node => node == "cabin-2" ? 20 : null);
        Assert.Equal(new long[] { 65556, 131092 }, catalog.Station("cabin-2")!.Positions.Select(p => p.SeatStation).ToArray());
        Assert.Equal(("Driver", "wheel-usb-hid"), (catalog.Station("cabin-2")!.Positions[0].Name, catalog.Station("cabin-2")!.Positions[0].Hardware));
        Assert.Empty(catalog.Station("lane-3-pc")!.Positions);

        using var env = new ServiceEnv();
        var service = new TrainingService(env.Store, env.Steps, catalog, env.Clock, null);
        CheckInRequest Req(string id, string station, params string[] replicas) => new(id, station, "DEV-002", null, replicas, null, CheckInMode.SelfTraining);
        Assert.Equal(RefusalCode.UnknownStation, service.CheckIn(Req("a", "nowhere")).Refusal!.Code);
        Assert.Equal(RefusalCode.StationInactive, service.CheckIn(Req("b", "desk-07")).Refusal!.Code);
        Assert.Equal(RefusalCode.UnknownReplica, service.CheckIn(Req("c", "lane-3-pc", "R-9999")).Refusal!.Code);
        Assert.Equal(RefusalCode.ReplicaInactive, service.CheckIn(Req("d", "lane-3-pc", "R-0417")).Refusal!.Code);
        var ok = service.CheckIn(Req("e", "lane-3-pc", "B-V01"));
        Assert.True(ok.Ok, ok.Refusal?.Message);
        Assert.Equal(641L, Assert.Single(ok.Value!.Replicas).DeviceType);
    }

    /// <summary>
    /// ⭐⭐ CE-4735 (E-43; user 2026-11-30 — per concrete device, the check-in's params on top) — a device's params through the REAL service: the replica's own
    /// (<c>replicas.json</c> <c>params</c>) under the check-in's FOR THAT REPLICA (keyed by replica id), merged key by key; a replica the check-in says nothing
    /// for keeps its own; a check-in params key that is not one of its replicas, or a non-object value, is refused <c>InvalidInput</c> naming it; a replica row's
    /// params that are not an object are a file error. 🔴 Mutation: <c>ForReplica</c> merging the replica's OVER the check-in's ⇒ the zoom reads 10 ⇒ red.
    /// </summary>
    [Fact]
    public void DeviceParams_TheReplicasOwn_UnderTheCheckInsForThatReplica()
    {
        var (st, rp) = Files(replicas: j => j.Replace("\"deviceType\": 641, \"active\": true,", "\"deviceType\": 641, \"active\": true, \"params\": { \"zoom\": 10, \"reticle\": \"mil\" },")
            .Replace("\"version\": 1 } ] }", "\"version\": 1 },\n  { \"id\": \"B-V02\", \"name\": \"b2\", \"kind\": \"binoculars\", \"deviceType\": 641, \"active\": true, \"params\": { \"zoom\": 10 }, \"tracker\": null, \"calibration\": null, \"driver\": { \"type\": \"virtual\" }, \"maintenance\": null, \"version\": 1 } ] }"));
        var files = new EquipmentCatalog(st, rp);
        Assert.Empty(files.Validate());
        using var env = new ServiceEnv();
        var service = new TrainingService(env.Store, env.Steps, new FileStationCatalog(files, _ => null), env.Clock, null);
        CheckInRequest Req(string id, string? p) => new(id, "lane-3-pc", "DEV-002", null, new[] { "B-V01", "B-V02" }, p is null ? null : JsonDocument.Parse(p).RootElement.Clone(), CheckInMode.SelfTraining);

        var ok = service.CheckIn(Req("a", """{ "B-V01": { "zoom": 5 } }"""));
        Assert.True(ok.Ok, ok.Refusal?.Message);
        var b1 = ok.Value!.Replicas.Single(r => r.Id == "B-V01").Params!.Value;
        Assert.Equal(5, b1.GetProperty("zoom").GetInt32());                         // the check-in's, over the replica's 10
        Assert.Equal("mil", b1.GetProperty("reticle").GetString());                  // the replica's own key the check-in did not set
        Assert.Equal(10, ok.Value.Replicas.Single(r => r.Id == "B-V02").Params!.Value.GetProperty("zoom").GetInt32());   // not named in the check-in: its own
        Assert.True(service.CheckOut(ok.Value.CheckIn, "done").Ok);

        var bad = service.CheckIn(Req("b", """{ "R-0417": { "zoom": 5 } }"""));
        Assert.Equal(RefusalCode.InvalidInput, bad.Refusal!.Code);
        Assert.Contains("'R-0417' is not a replica of this check-in", bad.Refusal.Message);
        Assert.Equal(RefusalCode.InvalidInput, service.CheckIn(Req("c", """{ "zoom": 5 }""")).Refusal!.Code);   // ⛔ the old flat form: one blob for every device
        Assert.Equal(RefusalCode.InvalidInput, service.CheckIn(Req("d", """{ "B-V01": 5 }""")).Refusal!.Code);

        Assert.Contains(Errors(replicas: j => j.Replace("\"deviceType\": 641, \"active\": true,", "\"deviceType\": 641, \"active\": true, \"params\": 7,")),
            x => x.Contains("replica 'B-V01': params must be an object", StringComparison.Ordinal));
    }

    /// <summary>
    /// ⭐⭐ CE-4730 (stations §23 RS-1 / RS-2 / RS-3, E-28; user 2026-12-03) — "seen" through the REAL service over the files: a VIRTUAL replica is always seen; a hardware one
    /// (<c>R-0417</c>, a USB-HID driver) is refused <c>ReplicaNotSeen</c> naming it unless the host's sightings HEARD it within the window — with no sighting source at all it is
    /// refused too, saying so; a refusal holds nothing (the replica stays free) and the same request is accepted once the replica is heard; after the window it is unseen again.
    /// 🔴 Mutation: the service not asking the sightings (<c>NeedsHearing</c> forced false) ⇒ the unheard row is accepted ⇒ red.
    /// </summary>
    [Fact]
    public void ReplicaSeen_AVirtualOneAlways_AHardwareOneOnlyWhenItsStationHeardIt()
    {
        var (st, rp) = Files();
        var files = new EquipmentCatalog(st, rp);
        using var env = new ServiceEnv();
        double now = 100;
        var sightings = new ReplicaSightings(() => now, windowSeconds: 2);
        CheckInRequest Req(string id, params string[] replicas) => new(id, "lane-3-pc", "DEV-002", null, replicas, null, CheckInMode.SelfTraining);

        var noSource = new TrainingService(env.Store, env.Steps, new FileStationCatalog(files, _ => null), env.Clock, null);   // a host with no sighting source
        var none = noSource.CheckIn(Req("a", "R-0417"));
        Assert.Equal(RefusalCode.ReplicaNotSeen, none.Refusal!.Code);
        Assert.Contains("R-0417", none.Refusal.Message);
        Assert.Contains("no replica sighting source", none.Refusal.Message);
        Assert.True(noSource.CheckIn(Req("v", "B-V01")).Ok);                       // a virtual replica needs none
        Assert.True(noSource.CheckOut(noSource.ReplicaHolder("B-V01")!, "done").Ok);

        var service = new TrainingService(env.Store, env.Steps, new FileStationCatalog(files, _ => null), env.Clock, null, sightings: sightings);
        var unheard = service.CheckIn(Req("b", "B-V01", "R-0417"));
        Assert.Equal(RefusalCode.ReplicaNotSeen, unheard.Refusal!.Code);
        Assert.Contains("R-0417", unheard.Refusal.Message);
        Assert.Null(service.ReplicaHolder("B-V01"));                                // a refusal holds nothing

        sightings.Heard("R-0417", now);
        var heard = service.CheckIn(Req("c", "B-V01", "R-0417"));
        Assert.True(heard.Ok, heard.Refusal?.Message);
        Assert.Equal(new[] { "B-V01", "R-0417" }, heard.Value!.Replicas.Select(r => r.Id).ToArray());
        Assert.True(service.CheckOut(heard.Value.CheckIn, "done").Ok);

        now += 2.5;                                                                 // past the window: silent again
        Assert.Equal(RefusalCode.ReplicaNotSeen, service.CheckIn(Req("d", "R-0417")).Refusal!.Code);
    }

    /// <summary><see cref="ReplicaSightings"/>: heard at t is seen until t + window and not after; a replica never heard is not seen; the station argument of the seam does not matter.</summary>
    [Fact]
    public void ReplicaSightings_AreSeenWithinTheWindowOfTheLastHearing()
    {
        double now = 5;
        var s = new ReplicaSightings(() => now, 2);
        Assert.False(s.Seen("R-1", now));
        s.Heard("R-1", 5);
        Assert.True(s.Seen("R-1", 5)); Assert.True(s.Seen("R-1", 7)); Assert.False(s.Seen("R-1", 7.01));
        Assert.False(s.Seen("R-2", 5));
        IReplicaSighting seam = s;
        Assert.True(seam.Seen("any-station", "R-1"));
        now = 8;
        Assert.False(seam.Seen("any-station", "R-1"));
        s.Heard("R-1", 8);
        Assert.True(seam.Seen("any-station", "R-1"));
    }

    /// <summary>
    /// ⭐⭐ CE-4737 (stations §23 LK-1 / LK-3) — the check-in's LINKS through the real service: a pair of two DIFFERENT replicas of the request itself is accepted and carried to
    /// the station in <c>CheckInInfo.Links</c>; anything else is refused <c>InvalidInput</c> naming the pair — not a pair, the same replica twice, a replica the request does not
    /// hold, the same pair twice, a replica with a third link. 🔴 Mutation: the "in this request" test dropped ⇒ the B-V99 row is accepted ⇒ red.
    /// </summary>
    [Fact]
    public void Links_APairOfTheRequestsOwnReplicas_IsCarried_AnythingElseIsRefusedNamingThePair()
    {
        var (st, rp) = Files(replicas: j => j.Replace("\"version\": 1 } ] }", "\"version\": 1 },\n  { \"id\": \"RF-V01\", \"name\": \"rf\", \"kind\": \"rangefinder\", \"deviceType\": 640, \"active\": true, \"tracker\": null, \"calibration\": null, \"driver\": { \"type\": \"virtual\" }, \"maintenance\": null, \"version\": 1 },\n  { \"id\": \"B-V02\", \"name\": \"b2\", \"kind\": \"binoculars\", \"deviceType\": 641, \"active\": true, \"tracker\": null, \"calibration\": null, \"driver\": { \"type\": \"virtual\" }, \"maintenance\": null, \"version\": 1 },\n  { \"id\": \"B-V03\", \"name\": \"b3\", \"kind\": \"binoculars\", \"deviceType\": 641, \"active\": true, \"tracker\": null, \"calibration\": null, \"driver\": { \"type\": \"virtual\" }, \"maintenance\": null, \"version\": 1 } ] }"));
        var files = new EquipmentCatalog(st, rp);
        using var env = new ServiceEnv();
        var service = new TrainingService(env.Store, env.Steps, new FileStationCatalog(files, _ => null), env.Clock, null);
        CheckInRequest Req(string id, string[][]? links, params string[] replicas) => new(id, "lane-3-pc", "DEV-002", null, replicas, null, CheckInMode.SelfTraining, Links: links);
        string[][] L(params string[][] pairs) => pairs;

        void Refused(string why, CheckInRequest r, string named)
        {
            var a = service.CheckIn(r);
            Assert.Equal(RefusalCode.InvalidInput, a.Refusal?.Code);
            Assert.Contains(named, a.Refusal!.Message);
            Assert.Null(service.ReplicaHolder("B-V01"));   // ⛔ a refused request holds nothing — " + why
        }
        Refused("not a pair", Req("a", L(new[] { "RF-V01" }), "RF-V01", "B-V01"), "PAIR");
        Refused("itself", Req("b", L(new[] { "B-V01", "B-V01" }), "RF-V01", "B-V01"), "[B-V01, B-V01]");
        Refused("not held", Req("c", L(new[] { "RF-V01", "B-V99" }), "RF-V01", "B-V01"), "[RF-V01, B-V99]");
        Refused("twice", Req("d", L(new[] { "RF-V01", "B-V01" }, new[] { "B-V01", "RF-V01" }), "RF-V01", "B-V01"), "twice");
        Refused("third", Req("e", L(new[] { "B-V01", "RF-V01" }, new[] { "B-V01", "B-V02" }, new[] { "B-V01", "B-V03" }), "RF-V01", "B-V01", "B-V02", "B-V03"), "[B-V01, B-V03]");

        var ok = service.CheckIn(Req("f", L(new[] { "RF-V01", "B-V01" }), "RF-V01", "B-V01"));
        Assert.True(ok.Ok, ok.Refusal?.Message);
        Assert.Equal(new[] { "RF-V01", "B-V01" }, Assert.Single(ok.Value!.Links!));
        Assert.True(service.CheckOut(ok.Value.CheckIn, "done").Ok);
        var plain = service.CheckIn(Req("g", null, "B-V01"));
        Assert.True(plain.Ok); Assert.Null(plain.Value!.Links);   // no links declared: none carried
    }

    /// <summary>
    /// ⭐⭐ CE-2522 (stations §24 PK-1a) — the check-in's CONTROLS through the real service: the service has no world, so it checks the SHAPE only — each entry names a replica of THIS request, once, with a drone id
    /// above 0; anything else is refused <c>InvalidInput</c> naming it and holds nothing. A good one is carried to the station in <c>CheckInInfo.Controls</c>; none declared ⇒ none carried.
    /// 🔴 Mutation: the "in this request" test dropped ⇒ the B-V99 row is accepted ⇒ red.
    /// </summary>
    [Fact]
    public void Controls_AReplicaOfTheRequestWithADroneId_IsCarried_AnythingElseIsRefusedNamingIt()
    {
        var (st, rp) = Files(replicas: j => j.Replace("\"version\": 1 } ] }", "\"version\": 1 },\n  { \"id\": \"RF-V01\", \"name\": \"rf\", \"kind\": \"rangefinder\", \"deviceType\": 640, \"active\": true, \"tracker\": null, \"calibration\": null, \"driver\": { \"type\": \"virtual\" }, \"maintenance\": null, \"version\": 1 },\n  { \"id\": \"B-V02\", \"name\": \"b2\", \"kind\": \"binoculars\", \"deviceType\": 641, \"active\": true, \"tracker\": null, \"calibration\": null, \"driver\": { \"type\": \"virtual\" }, \"maintenance\": null, \"version\": 1 },\n  { \"id\": \"B-V03\", \"name\": \"b3\", \"kind\": \"binoculars\", \"deviceType\": 641, \"active\": true, \"tracker\": null, \"calibration\": null, \"driver\": { \"type\": \"virtual\" }, \"maintenance\": null, \"version\": 1 } ] }"));
        var files = new EquipmentCatalog(st, rp);
        using var env = new ServiceEnv();
        var service = new TrainingService(env.Store, env.Steps, new FileStationCatalog(files, _ => null), env.Clock, null);
        CheckInRequest Req(string id, ControlPick[]? controls, params string[] replicas) => new(id, "lane-3-pc", "DEV-002", null, replicas, null, CheckInMode.SelfTraining, Controls: controls);
        ControlPick[] C(params ControlPick[] picks) => picks;

        void Refused(CheckInRequest r, string named)
        {
            var a = service.CheckIn(r);
            Assert.Equal(RefusalCode.InvalidInput, a.Refusal?.Code);
            Assert.Contains(named, a.Refusal!.Message);
            Assert.Null(service.ReplicaHolder("B-V01"));   // a refused request holds nothing
        }
        Refused(Req("a", C(new ControlPick("B-V99", 1007)), "RF-V01", "B-V01"), "'B-V99'");                       // not a replica of this request
        Refused(Req("b", C(new ControlPick("B-V01", 1007), new ControlPick("B-V01", 1008)), "RF-V01", "B-V01"), "twice");     // two entries for one replica
        Refused(Req("c", C(new ControlPick("B-V01", 0)), "RF-V01", "B-V01"), "above 0");                           // an id that is no drone's
        Refused(Req("d", C(new ControlPick("B-V01", -1)), "RF-V01", "B-V01"), "above 0");                          // −1 is the WIRE's word, never a check-in's

        var ok = service.CheckIn(Req("e", C(new ControlPick("B-V01", 1007)), "RF-V01", "B-V01"));
        Assert.True(ok.Ok, ok.Refusal?.Message);
        Assert.Equal(new ControlPick("B-V01", 1007), Assert.Single(ok.Value!.Controls!));
        Assert.True(service.CheckOut(ok.Value.CheckIn, "done").Ok);
        var plain = service.CheckIn(Req("f", null, "B-V01"));
        Assert.True(plain.Ok); Assert.Null(plain.Value!.Controls);   // none declared: none carried
    }

    /// <summary>A host with no training has neither file: an EMPTY, VALID catalogue; a file that does not parse is an error naming it.</summary>
    [Fact]
    public void FromBytes_NoFilesIsEmptyAndValid_AnUnparsableFileIsAnError()
    {
        var empty = EquipmentCatalog.FromBytes(null, null, out var none);
        Assert.Empty(none);
        Assert.Empty(empty.Stations.Stations);
        EquipmentCatalog.FromBytes(System.Text.Encoding.UTF8.GetBytes("{ not json"), null, out var bad);
        Assert.Contains(bad, x => x.StartsWith("stations.json: does not parse", StringComparison.Ordinal));
    }

    /// <summary>The repo's dev equipment (<c>training/stations.json</c>, <c>training/equipment/replicas.json</c>) is valid and names the built device types.</summary>
    [Fact]
    public void TheRepoDevEquipment_IsValid()
    {
        string root = Path.Combine(SeedRailsPaths.RepoRoot(), "training");
        static byte[]? Bytes(string p) => File.Exists(p) ? File.ReadAllBytes(p) : null;
        var c = EquipmentCatalog.FromBytes(Bytes(Path.Combine(root, EquipmentCatalog.StationsPath)), Bytes(Path.Combine(root, EquipmentCatalog.ReplicasPath)), out var errors);
        Assert.Empty(errors);
        Assert.NotEmpty(c.Stations.Stations);
        Assert.NotEmpty(c.Replicas.Replicas);
        // ⭐ CE-3510 (training §22 RW-3) — the virtual rifle replica stands for an M4A1 (625) carried in his hands; a replica with no weapon has none
        // ⭐ CE-4827 (stations §20a) — the fire-control cabin: a cabin station whose vehicle is the RWS cabin type (123), the designator cabin's positions
        var fc = c.Stations.Stations.Single(x => x.Id == "cabin-fc");
        Assert.True(fc.IsCabin);
        Assert.Equal(123L, fc.Vehicle!.Type);
        Assert.Equal(new[] { "Driver", "Gunner" }, fc.Positions!.Select(x => x.VehicleSeat).ToArray());
        Assert.Equal(122L, c.Stations.Stations.Single(x => x.Id == "cabin-1").Vehicle!.Type);
        Assert.Equal(625L, c.Replica("R-V01")!.Weapon);
        Assert.Equal(625L, c.ToReplicaDef("R-V01")!.Weapon);
        Assert.Equal(626L, c.Replica("R-V02")!.Weapon);   // ⭐ CE-3512 (RW-8) — the pistol replica stands for a Glock 17
        Assert.Equal(626L, c.ToReplicaDef("R-V02")!.Weapon);
        Assert.Null(c.Replica("B-V01")!.Weapon);
        Assert.Equal(0L, c.ToReplicaDef("B-V01")!.Weapon);
    }

    /// <summary>⭐ CE-3510 (RW-3) — a replica row's <c>weapon</c> is a TKB type: 0 or less is refused at load with a sentence naming the row and the field;
    /// a row without one writes no <c>weapon</c> key (the file round-trips). 🔴 Mutation: the rule dropped ⇒ red.</summary>
    [Fact]
    public void AReplicasWeapon_IsATkbType_AndARowWithoutOneWritesNoKey()
    {
        var stations = new StationsFile(1, Array.Empty<StationRow>());
        var replicas = new ReplicasFile(1, new[] { new ReplicaRow("R-9", "Rifle", "rifle", 649, true, null, null, Samples.Json("{\"type\": \"virtual\"}"), null, 1, null, 0) });
        var errors = new EquipmentCatalog(stations, replicas).Validate(null);
        Assert.Contains(errors, e => e.Contains("replica 'R-9'", StringComparison.Ordinal) && e.Contains("weapon", StringComparison.Ordinal));
        string none = TrainingJson.Serialize(new ReplicaRow("B-9", "Binoculars", "binoculars", 641, true, null, null, Samples.Json("{\"type\": \"virtual\"}"), null, 1));
        Assert.DoesNotContain("weapon", none, StringComparison.Ordinal);
    }

    /// <summary>Writes the dev equipment files through the ONE serializer (run once with <c>HROT_WRITE_TRAINING_EQUIPMENT=1</c>), so they round-trip byte-identical.</summary>
    [Fact]
    public void WriteTheDevEquipment_WhenAsked()
    {
        if (Environment.GetEnvironmentVariable("HROT_WRITE_TRAINING_EQUIPMENT") != "1") return;
        string root = Path.Combine(SeedRailsPaths.RepoRoot(), "training");
        var stations = new StationsFile(1, new[]
        {
            new StationRow("desk-01", "Training room — desk 1", "desk-01", true, new[] { CheckInMode.SelfTraining, CheckInMode.InstructorLed },
                new Dictionary<string, string>(), null, null, new[] { "B-V01", "B-V02", "B-V03", "R-V01", "R-V02" }, new StationCheckInRow(true, Array.Empty<string>(), 1), 1),
            new StationRow("cabin-1", "Vehicle cabin 1", "cabin-1", true, new[] { CheckInMode.SelfTraining, CheckInMode.InstructorLed },
                null, null, null, null, new StationCheckInRow(true, Array.Empty<string>(), 2), 1, "cabin",
                // ⭐ CE-4750 — the cabin's vehicle spawn point per cabin scenario (a point area is never drawn at random, CE-4728)
                new CabinVehicleRow(122, new Dictionary<string, string> { ["tests/tr-cabin-checkin"] = "@Start", ["tests/tr-cabin-checkout-one"] = "@Start", ["tests/tr-cabin-last-out"] = "@Start", ["tests/tr-cabin-second-finds-vehicle"] = "@Start", ["tests/tr-cabin-drive"] = "@Start", ["tests/tr-cabin-reverse"] = "@Start", ["tests/tr-cabin-only-driver-drives"] = "@Start", ["tests/tr-cabin-only-gunner-lases"] = "@Start", ["tests/tr-cabin-driver-alone"] = "@Start", ["tests/tr-cabin-ltd-marks"] = "@Start", ["tests/tr-cabin-ltd-slew"] = "@Start" }, null),
                new[] { new CabinPositionRow(1, "Driver", Samples.Json("{\"type\": \"virtual\"}")), new CabinPositionRow(2, "Gunner", Samples.Json("{\"type\": \"virtual\"}")) }),
            // ⭐ CE-4827 — the fire-control cabin: the RWS console on the Gunner seat (type 123); its scenarios come later
            new StationRow("cabin-fc", "Fire-control cabin", "cabin-fc", true, new[] { CheckInMode.SelfTraining, CheckInMode.InstructorLed },
                null, null, null, null, new StationCheckInRow(true, Array.Empty<string>(), 2), 1, "cabin",
                new CabinVehicleRow(123, new Dictionary<string, string> { ["tests/fc-procedure-record"] = "@Start", ["tests/fc-tracking-record"] = "@Start", ["tests/fc-console-exposure-record"] = "@Start",
                    ["training/firecontrol/fc-cabin"] = "@Start", ["rehearsal/firecontrol/fc-cabin-check"] = "@Start", ["rehearsal/firecontrol/fc-cabin-check-l2"] = "@Start", ["rehearsal/firecontrol/fc-cabin-check-l3"] = "@Start", ["tests/fc-course-smoke-l1"] = "@Start", ["tests/fc-course-smoke-l2"] = "@Start", ["tests/fc-course-smoke-l3"] = "@Start", ["tests/fc-static"] = "@Start", ["tests/fc-movers"] = "@Start", ["tests/fc-windows"] = "@Start", ["tests/fc-fleeting"] = "@Start", ["tests/fc-nofire"] = "@Start", ["tests/fc-procedure"] = "@Start", ["tests/fc-debrief-c6"] = "@Start" }, null),
                new[] { new CabinPositionRow(1, "Driver", Samples.Json("{\"type\": \"virtual\"}")), new CabinPositionRow(2, "Gunner", Samples.Json("{\"type\": \"virtual\"}")) }),
        });
        var replicas = new ReplicasFile(1, new[]
        {
            new ReplicaRow("B-V01", "Binoculars (virtual)", "binoculars", 641, true, null, null, Samples.Json("{\"type\": \"virtual\"}"), null, 1),
            new ReplicaRow("RF-V01", "Rangefinder (virtual)", "rangefinder", 640, true, null, null, Samples.Json("{\"type\": \"virtual\"}"), null, 1),
            // ⭐ CE-4735 (E-43 layer ②) — a replica with its OWN params, so tr-device-params-layers can see the replica layer and the check-in over it
            new ReplicaRow("B-V02", "Binoculars 2 (virtual, preset 10x)", "binoculars", 641, true, null, null, Samples.Json("{\"type\": \"virtual\"}"), null, 1, Samples.Json("{\"zoom\": 10}")),
            new ReplicaRow("B-V03", "Binoculars 3 (virtual, preset 10x)", "binoculars", 641, true, null, null, Samples.Json("{\"type\": \"virtual\"}"), null, 1, Samples.Json("{\"zoom\": 10}")),
            // ⭐ tr-checkin-replica-inactive — a replica marked out of service (E-27): a check-in naming it is refused ReplicaInactive
            new ReplicaRow("B-X01", "Binoculars (virtual, OUT OF SERVICE)", "binoculars", 641, false, null, null, Samples.Json("{\"type\": \"virtual\"}"), null, 1),
            // ⭐ CE-4785 — the virtual RIFLE replica (the weapon device 649) · ⭐ CE-3510 (training §22 RW-3) — standing for an M4A1 carried in his hands (625)
            new ReplicaRow("R-V01", "Rifle (virtual)", "rifle", 649, true, null, null, Samples.Json("{\"type\": \"virtual\"}"), null, 1, null, 625),
            // ⭐ CE-3512 (training §22 RW-8) — the virtual PISTOL replica: the same device 649, standing for a Glock 17 (626: semi only)
            new ReplicaRow("R-V02", "Pistol (virtual)", "pistol", 649, true, null, null, Samples.Json("{\"type\": \"virtual\"}"), null, 1, null, 626),
        });
        Directory.CreateDirectory(Path.Combine(root, "equipment"));
        File.WriteAllBytes(Path.Combine(root, EquipmentCatalog.StationsPath), TrainingJson.ToBytes(stations));
        File.WriteAllBytes(Path.Combine(root, EquipmentCatalog.ReplicasPath), TrainingJson.ToBytes(replicas));
    }
}

internal static class SeedRailsPaths
{
    public static string RepoRoot()
    {
        var d = new DirectoryInfo(AppContext.BaseDirectory);
        while (d is not null && !File.Exists(Path.Combine(d.FullName, "HROT.sln"))) d = d.Parent;
        return d?.FullName ?? throw new InvalidOperationException("repo root not found");
    }
}
