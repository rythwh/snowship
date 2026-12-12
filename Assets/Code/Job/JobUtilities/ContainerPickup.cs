using System.Collections.Generic;
using Snowship.NResource;

namespace Snowship.NJob
{
	public class ContainerPickup
	{
		public IContainer container;
		public List<ResourceAmount> resourcesToPickup;

		public ContainerPickup(IContainer container, List<ResourceAmount> resourcesToPickup) {
			this.container = container;
			this.resourcesToPickup = resourcesToPickup;
		}
	}
}