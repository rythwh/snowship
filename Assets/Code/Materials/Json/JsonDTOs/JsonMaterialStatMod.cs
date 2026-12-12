using Newtonsoft.Json;
using Newtonsoft.Json.Converters;

namespace Snowship.NMaterial
{
	public sealed class JsonMaterialStatMod
	{
		// Saved by name; reading also accepts the old integers (ENT-18)
		[JsonProperty("stat"), JsonConverter(typeof(StringEnumConverter))] public EStat Stat { get; set; }
		[JsonProperty("operation"), JsonConverter(typeof(StringEnumConverter))] public EStatOperation Operation { get; set; }
		[JsonProperty("value")] public float Value { get; set; }
	}
}
