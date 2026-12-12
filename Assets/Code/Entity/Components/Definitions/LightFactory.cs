using Snowship.NUtilities;
using UnityEngine;

namespace Snowship.NEntity
{
	public class LightFactory : IJsonComponentFactory
	{
		public EEntityComponent Id => EEntityComponent.Light;

		public IComponent Create(JsonArgs args)
		{
			int radius = args.GetIntOrDefault("radius", 0);
			// Hex without '#', as in legacy objects.txt (e.g. "E67E22")
			string colour = args.GetStringOrDefault("colour", "FFFFFF");
			return new LightComponent(radius, ColourUtilities.HexToColor(colour));
		}
	}
}
