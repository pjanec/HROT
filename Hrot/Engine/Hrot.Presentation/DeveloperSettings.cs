using System;
using System.Text.Json;
using NodeEditor.Core.IO;

namespace Hrot.UI.Common
{
    /// <summary>
    /// ⭐⭐ <c>CE-6558</c> (docs/DESIGN_Orders_Params_Entity_Classes.md §14.7 D5) — <c>View ▸ Settings ▸ Developer mode</c>: what a developer sees and an
    /// instructor does not. 🔒 User, 2026-12-17: <i>"hide demos behind a developer-mode switch"</i>. OFF by default; one file in the user folder
    /// (<see cref="FileName"/>, beside <c>performance.json</c>), read once and kept in step with every change, applied at once.
    /// <para>Today it gates ONE thing: the tests, samples and demos in the task picker (<c>TaskPicker.IsHiddenGroup</c>) — off ⇒ not listed and no
    /// <i>Show tests and demos</i> tick; on ⇒ the tick. ⚠ The HTTP / MCP behaviour list is NOT gated: agents and scenario tests author with the test trees.</para>
    /// </summary>
    public sealed record DeveloperSettings
    {
        /// <summary>The file's name in the user folder.</summary>
        public const string FileName = "developer.json";

        /// <summary>Developer mode: the tests, samples and demos are offered (behind the picker's tick).</summary>
        public bool DeveloperMode { get; init; }

        /// <summary>The defaults: developer mode off.</summary>
        public static DeveloperSettings Default { get; } = new();

        private static DeveloperSettings? s_current;

        /// <summary>The setting in force: the user file, read once (a missing or bad file ⇒ <see cref="Default"/>). Tests set it.</summary>
        public static DeveloperSettings Current
        {
            get => s_current ??= Load(UserFiles.TryPathOf(FileName));
            set => s_current = value ?? Default;
        }

        /// <summary>Sets <see cref="Current"/> and writes the user file (the menu's choice).</summary>
        public static void Change(DeveloperSettings settings)
        {
            Current = settings;
            SafeTextFile.TryWrite(UserFiles.TryPathOf(FileName), JsonSerializer.Serialize(settings, Fdp.Core.Serialization.FdpJsonOptionsRegistry.Indented));
        }

        /// <summary>The file at <paramref name="path"/>; <see cref="Default"/> when it is missing or unreadable (never throws).</summary>
        public static DeveloperSettings Load(string? path)
        {
            var text = SafeTextFile.TryRead(path);
            if (string.IsNullOrWhiteSpace(text)) return Default;
            try { return JsonSerializer.Deserialize<DeveloperSettings>(text!, Fdp.Core.Serialization.FdpJsonOptionsRegistry.DefaultRelaxed) ?? Default; }
            catch (Exception) { return Default; }
        }
    }
}
