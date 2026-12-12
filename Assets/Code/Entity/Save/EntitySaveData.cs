using System.Collections.Generic;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace Snowship.NEntity
{
	// Every entity in the world, as saved. Static data (sprites, costs, stats) comes back from the definition on load.
	public sealed class EntitiesSaveData
	{
		public const int CurrentVersion = 1;

		[JsonProperty("version")] public int Version { get; set; } = CurrentVersion;
		[JsonProperty("entities")] public List<EntitySaveData> Entities { get; set; } = new();

		public string ToJson(bool indented = false)
		{
			return JsonConvert.SerializeObject(this, indented ? Formatting.Indented : Formatting.None);
		}

		public static EntitiesSaveData FromJson(string json)
		{
			return JsonConvert.DeserializeObject<EntitiesSaveData>(json);
		}
	}

	// One entity. References are stable keys: the tile by its grid position, other entities by Id.
	public sealed class EntitySaveData
	{
		// Entity.Id when saved. Ids are a per-session counter, so a loaded entity gets a new Id;
		// EntitySaveService.Load maps saved ids to the new entities for anything that refers to one.
		[JsonProperty("id")] public int Id { get; set; }
		[JsonProperty("definition")] public string DefinitionId { get; set; }
		[JsonProperty("material", NullValueHandling = NullValueHandling.Ignore)] public string MaterialId { get; set; }
		[JsonProperty("x")] public int X { get; set; }
		[JsonProperty("y")] public int Y { get; set; }
		[JsonProperty("rotation")] public int Rotation { get; set; }
		// False for a blueprint; its build job is made again on load
		[JsonProperty("built")] public bool Built { get; set; }
		// ISaveableComponent.SaveKey -> that component's state
		[JsonProperty("components", NullValueHandling = NullValueHandling.Ignore)] public Dictionary<string, JObject> Components { get; set; }
	}
}
