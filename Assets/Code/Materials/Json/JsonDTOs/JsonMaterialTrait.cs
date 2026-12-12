using Newtonsoft.Json;
using Newtonsoft.Json.Converters;
using Newtonsoft.Json.Linq;

namespace Snowship.NMaterial
{
	public sealed class JsonMaterialTrait
	{
		// Saved by name; reading also accepts the old integers (ENT-18)
		[JsonProperty("type"), JsonConverter(typeof(StringEnumConverter))] public ETrait Type;
		[JsonProperty("data")] public JObject Data;
	}
}
