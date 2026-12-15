using System.Collections.Generic;

namespace Snowship.NResource
{
	public class Food : Resource
	{
		public int nutrition = 0;

		public Food(
			EResource type,
			ResourceGroup.ResourceGroupEnum groupType,
			HashSet<ResourceClassEnum> classes,
			int weight,
			int volume,
			int price,
			int fuelEnergy,
			int nutrition
		) : base(
			type,
			groupType,
			classes,
			weight,
			volume,
			price,
			fuelEnergy
		) {
			this.nutrition = nutrition;
		}
	}
}