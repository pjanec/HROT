namespace Fdp.Toolkit.Orchestration.Handlers
{
	/// <summary>
	/// Reference implementation of the scenario-load Cluster handler.
	/// </summary>
	public sealed class ReferenceScenarioLoadHandler : IClusterStateHandler
	{
		private readonly Fdp.Toolkit.Scenario.ScenarioSerializer _serializer;
		private readonly IScenarioLoader _scenarioLoader;
		private readonly Fdp.Core.EntityRepository? _world;

		private string? _pendingJson;
		private System.Guid? _pendingTransactionId;
		private int _prepareCallCount;

		/// <summary>
		/// Number of times <see cref="PrepareAsync"/> has been invoked.
		/// For integration-test assertions only.
		/// </summary>
		public int PrepareCallCountForTest => _prepareCallCount;

		public ReferenceScenarioLoadHandler(
			Fdp.Toolkit.Scenario.ScenarioSerializer serializer,
			IScenarioLoader scenarioLoader,
			Fdp.Core.EntityRepository? world = null)
		{
			_serializer = serializer ?? throw new System.ArgumentNullException(nameof(serializer));
			_scenarioLoader = scenarioLoader ?? throw new System.ArgumentNullException(nameof(scenarioLoader));
			_world = world;
		}

		/// <inheritdoc />
		public bool CanHandle(NodeOpType operation) => operation == NodeOpType.PrepareLive;

		/// <inheritdoc />
		public System.Threading.Tasks.Task<object?> PrepareAsync(ExecuteNodeOpIntent intent, System.Threading.CancellationToken ct)
		{
			_prepareCallCount++;
			_pendingJson = null;
			_pendingTransactionId = null;

			// DomainPayload may be a plain string (legacy / test path) or an
			// EditLoadHandlerPayload record struct used by ClusterMaster's fan-out.
			var scenarioId = intent.DomainPayload is EditLoadHandlerPayload elp
				? elp.ScenarioId
				: intent.DomainPayload as string;
			Fdp.Core.Logging.FdpLog<ReferenceScenarioLoadHandler>.Info(
				"[ReferenceScenarioLoadHandler] PrepareAsync called. Operation={0}, ScenarioId={1}, PayloadType={2}",
				intent.Operation,
				scenarioId ?? "(null)",
				intent.DomainPayload?.GetType().Name ?? "(null)");
			if (string.IsNullOrWhiteSpace(scenarioId))
				return System.Threading.Tasks.Task.FromResult<object?>(null);

			_pendingJson = _scenarioLoader.TryLoadScenarioJson(scenarioId);
			if (_pendingJson != null)
				_pendingTransactionId = intent.TransactionId;
			else
				// ⭐⭐ CE-16030 — a load that finds NOTHING used to be completely silent: `Commit` returned early and the caller
				//   saw an empty world with no clue why. 📐 Measured on `RoundTrip_SimHost_EntitiesMatchAfterLoad` (0 of 3 restored).
				//   ⚠ It stays a NO-OP rather than a throw — a node may legitimately be asked for a scenario it does not hold —
				//   but it no longer does so without a word.
				Fdp.Core.Logging.FdpLog<ReferenceScenarioLoadHandler>.Warn(
					"[ReferenceScenarioLoadHandler] no scenario JSON for '{0}' matching subsystem '{1}' — COMMIT WILL RESTORE NOTHING.",
					scenarioId, _scenarioLoader?.ToString() ?? "(loader)");

			return System.Threading.Tasks.Task.FromResult<object?>(null);
		}

		/// <inheritdoc />
		public void Commit(ExecuteNodeOpIntent intent, Fdp.Core.EntityRepository? repo)
		{
			if (_pendingJson == null || _pendingTransactionId != intent.TransactionId) return;

			var targetRepo = repo ?? _world;
			if (targetRepo == null)
			{
				_pendingJson = null;
				_pendingTransactionId = null;
				return;
			}

			try
			{
				_serializer.Deserialize(targetRepo, _pendingJson);
			}
			finally
			{
				_pendingJson = null;
				_pendingTransactionId = null;
			}
		}

		/// <inheritdoc />
		public void Abort(ExecuteNodeOpIntent intent, Fdp.Core.EntityRepository? repo)
		{
			_pendingJson = null;
			_pendingTransactionId = null;
		}
	}
}
