using System;
using JetBrains.Annotations;
using Snowship.NEntity;
using UnityEngine;

namespace Snowship.NJob
{
	// The build job for an existing blueprint, made the way SelectionManager.CreateJobAtTile makes one
	[UsedImplicitly]
	public class EntityBuildJobFactory : IBlueprintJobFactory
	{
		private readonly JobManager jobM;
		private readonly JsonEntityRegistry entityDefinitions;
		private readonly EntityRegistry entityRegistry;
		private readonly BlueprintBuilder blueprintBuilder;

		public EntityBuildJobFactory(JobManager jobM, JsonEntityRegistry entityDefinitions, EntityRegistry entityRegistry, BlueprintBuilder blueprintBuilder)
		{
			this.jobM = jobM;
			this.entityDefinitions = entityDefinitions;
			this.entityRegistry = entityRegistry;
			this.blueprintBuilder = blueprintBuilder;
		}

		public void CreateBuildJob(Entity blueprint, string materialId, int rotation)
		{
			EntityBuildJob job = null;
			try {
				EntityBuildJobParams jobParams = new(entityDefinitions.Get(blueprint.DefinitionId));
				jobParams.SetMaterial(materialId);
				jobParams.SetRotation(rotation);
				job = new EntityBuildJob(blueprint.Get<WorldLocationComponent>().Tile, jobParams);
				job.InitializeEntity(blueprint);
			} catch (Exception e) {
				// As in CreateJobAtTile: no half-made job, and no blueprint that nothing will build
				Debug.LogException(e);
				job?.Close();
				blueprintBuilder.RemoveBlueprint(entityRegistry, blueprint);
				return;
			}
			jobM.AddJob(job);
		}
	}
}
