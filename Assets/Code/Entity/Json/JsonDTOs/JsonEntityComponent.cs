using Newtonsoft.Json;
using Newtonsoft.Json.Converters;
using Newtonsoft.Json.Linq;

namespace Snowship.NEntity
{
	public sealed class JsonEntityComponent
	{
		// Saved by name; reading also accepts the old integers (ENT-18)
		[JsonProperty("type"), JsonConverter(typeof(StringEnumConverter))] public EEntityComponent Type { get; set; }
		[JsonProperty("data")] public JObject Data { get; set; }
	}
}
