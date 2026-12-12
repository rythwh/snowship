using Newtonsoft.Json.Linq;
using Snowship.NMaterial;
using Snowship.NResource;

namespace Snowship.NEntity
{
	// A component with state that the definition can't give back on load (decision D5). Components without one
	// (Building, Rendering, Light...) are rebuilt from the definition.
	public interface ISaveableComponent : IComponent
	{
		// The component's name in the save. Fixed: never the class name or the EEntityComponent number (ENT-18).
		string SaveKey { get; }

		// Null when there is nothing to save
		JObject SaveState();

		// Called on a freshly built entity, after it is placed (and built, if it was)
		void LoadState(JObject state, EntityLoadContext context);
	}

	public sealed class EntityLoadContext
	{
		public IResourceQuery Resources { get; }
		// Null skips the checks against materials.json
		public MaterialRegistry Materials { get; }

		public EntityLoadContext(IResourceQuery resources, MaterialRegistry materials)
		{
			Resources = resources;
			Materials = materials;
		}
	}
}
