using System;
using System.Numerics;
using System.Runtime.InteropServices;
using Fdp.Core;
using Fdp.Toolkit.Tkb.Domain;

namespace Fdp.Toolkit.Squad.Command
{
    /// <summary>⭐ <c>CE-13315</c> (📄 docs/designs/urban-incident/DESIGN_Urban_Incident_Response.md §21.5, IR-24) — where an incident stands. It never goes back.</summary>
    public enum IncidentState : byte { None = 0, Called = 1, Dispatched = 2, Assessing = 3, Securing = 4, Working = 5 }

    /// <summary>
    /// ⭐⭐ <c>CE-13315</c> (§21.5) — the dispatch HQ's picture of the incident it answers: the FOLD of an emergency request writes the point and the counts
    /// (<see cref="IncidentPictureOps.FoldRequest"/>), the HQ's own brain the state and the leads. Both on the HQ's own entity; brain-local, never saved.
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    [ComponentId(GlobalComponentIds.IncidentPicture)]
    [DataPolicy(DataPolicy.NoScenario)]
    public struct IncidentPicture
    {
        /// <summary>One incident for now: 1.</summary>
        public ushort Id;
        public IncidentState State;
        public SimInstant StateSince, CalledAt;
        public Vector3 Point;
        /// <summary>The HIGHEST counts any Casevac request reported (callers re-report the same casualties).</summary>
        public byte Casualties, Wia, Kia;
        /// <summary>The service of the group that leads, meaningful when <see cref="HasLead"/> is 1.</summary>
        public EmergencyService LeadService;
        public byte HasLead;
        /// <summary>Network ids of the leading GROUP and of each service's scene commander (0 = none).</summary>
        public int LeadNetId, PoliceLeadNetId, FireLeadNetId, AmbulanceLeadNetId;
        /// <summary>1 once the police lead reported its cordon up (<see cref="ProgressKind.ObjectiveSecure"/>).</summary>
        public byte Secure;
        /// <summary>The HQ's merge distance (m), copied from its SOP params by its brain; 0 ⇒ <see cref="IncidentPictureOps.DefaultMergeMetres"/>.</summary>
        public float MergeMetres;
        /// <summary>⭐ slice C (§21.6) — the scene plan's places, answered by the EQS once (or the incident point when it gave none): the rendezvous and a
        /// stand per service, each with its "known" flag.</summary>
        public Vector3 Rvp, PoliceStand, AmbulanceStand;
        public byte HasRvp, HasPoliceStand, HasAmbulanceStand;
        /// <summary>When the places were first asked (sim s); 0 = not yet.</summary>
        public SimInstant SceneAskedAt;
        /// <summary>1 once the ambulances waiting at the rendezvous were called in.</summary>
        public byte AmbulancesCalledIn;
        /// <summary>⭐ <c>CE-13315</c> slice C — how many times an empty rendezvous answer was asked again with a smaller ring (<c>IncidentScene</c>).</summary>
        public byte RvpTries;
        /// <summary>⭐ <c>CE-13356</c> (SD-12) — 1 once a responder on scene has reported the incident's fire to the HQ (a FireService request, once).</summary>
        public byte FireReported;
        /// <summary>⭐ <c>CE-13360</c> (§3.1, IR-14) — the scene plan's CASUALTY CLEARING STATION (<c>FindCasualtyClearingStation</c>), where the police carry the
        /// urgent cases and the walking wounded go; <see cref="CcsPublished"/> 1 once it stands on the map as a <c>CCS</c> Point marker.</summary>
        public System.Numerics.Vector3 Ccs;
        public byte HasCcs, CcsPublished;
    }

    /// <summary>⭐ <c>CE-13315</c> — how a request report lands in the incident picture.</summary>
    public static class IncidentPictureOps
    {
        /// <summary>A request farther than this from the incident's point does not move it (m).</summary>
        public const float DefaultMergeMetres = 300f;

        /// <summary>
        /// A Casevac / Police / FireService request that landed at <paramref name="toUnit"/>: the first one makes the picture (Called, at the point); a later
        /// one within the merge distance moves the point to it; Casevac counts keep the highest of each. Any other request is ignored.
        /// Serial code only (the staff's inbox): it adds the component with its values.
        /// </summary>
        public static void FoldRequest(EntityRepository repo, Entity toUnit, in CommandReport r, SimInstant now)
        {
            var kind = (RequestKind)r.Subtype;
            if (kind is not (RequestKind.Casevac or RequestKind.Police or RequestKind.FireService)) return;
            if (!repo.IsComponentTypeRegistered<IncidentPicture>()) return;
            if (!repo.HasComponent<IncidentPicture>(toUnit))
            {
                var fresh = new IncidentPicture { Id = 1, State = IncidentState.Called, StateSince = now, CalledAt = now, Point = r.At };
                Count(ref fresh, kind, in r);
                repo.AddComponent(toUnit, fresh);
                return;
            }
            ref var p = ref repo.GetComponentRW<IncidentPicture>(toUnit);
            float merge = p.MergeMetres > 0f ? p.MergeMetres : DefaultMergeMetres;
            if (Vector2.Distance(new Vector2(p.Point.X, p.Point.Y), new Vector2(r.At.X, r.At.Y)) <= merge) p.Point = r.At;
            Count(ref p, kind, in r);
        }

        private static void Count(ref IncidentPicture p, RequestKind kind, in CommandReport r)
        {
            if (kind != RequestKind.Casevac) return;
            p.Casualties = Math.Max(p.Casualties, r.Count);
            p.Wia = Math.Max(p.Wia, r.Wia);
            p.Kia = Math.Max(p.Kia, r.Kia);
        }
    }
}
