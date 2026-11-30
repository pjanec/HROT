using System;
using System.IO;
using Hrot.Training;
using Hrot.Training.Contracts;

namespace Hrot.Training.Http
{
    /// <summary>
    /// ⭐ CE-4730 (stations §8 / §9; data-and-rules §23 SV-7), moved here by CE-4761 part 2 (§41 CL-4) — a host's READ of the installer's equipment files under the NAS training root
    /// (<c>stations.json</c>, <c>equipment/replicas.json</c>, read-only content — the store does not own them), validated as a pair and handed to the training
    /// service as its station catalogue. ⭐ The file IO lives HERE, in the hosting assembly — outside Hrot.Training / Hrot.Training.Contracts, which only the store may let touch files (<c>Store_OnlyTheStoreTouchesFiles</c>). ONE reader for the editor and the CGF node. Every load-time
    /// error is printed once (the installer's sentence); the catalogue keeps what parsed. A host with no files gets an empty, valid catalogue.
    /// </summary>
    public static class TrainingEquipment
    {
        public static FileStationCatalog Read(string trainingRoot, Func<long, string, bool>? elementExists = null)
        {
            static byte[]? Bytes(string path) => File.Exists(path) ? File.ReadAllBytes(path) : null;
            var files = EquipmentCatalog.FromBytes(Bytes(Path.Combine(trainingRoot, EquipmentCatalog.StationsPath)),
                                                   Bytes(Path.Combine(trainingRoot, EquipmentCatalog.ReplicasPath)), out var errors, elementExists);
            foreach (string e in errors) Console.WriteLine("[Training] " + e);
            return new FileStationCatalog(files);
        }
    }
}
