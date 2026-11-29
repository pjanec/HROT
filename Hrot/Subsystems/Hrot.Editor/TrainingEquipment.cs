using System;
using System.IO;
using Hrot.Training;
using Hrot.Training.Contracts;

namespace Hrot.Editor
{
    /// <summary>
    /// ⭐ CE-4730 (stations §8 / §9; data-and-rules §23 SV-7) — the editor's READ of the installer's equipment files under the NAS training root
    /// (<c>stations.json</c>, <c>equipment/replicas.json</c>, read-only content — the store does not own them), validated as a pair and handed to the training
    /// service as its station catalogue. ⭐ The file IO lives HERE, outside the training assemblies (<c>Store_OnlyTheStoreTouchesFiles</c>). Every load-time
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
