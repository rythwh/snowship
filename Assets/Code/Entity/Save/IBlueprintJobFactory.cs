namespace Snowship.NEntity
{
	// Makes the build job for a blueprint that already exists, e.g. one loaded from a save. Implemented in NJob
	// (EntityBuildJobFactory), so the entity code doesn't depend on the job system.
	public interface IBlueprintJobFactory
	{
		void CreateBuildJob(Entity blueprint, string materialId, int rotation);
	}
}
