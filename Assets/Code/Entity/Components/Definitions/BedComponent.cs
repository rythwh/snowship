using System;
using Snowship.NHuman;
using Snowship.NMap.NTile;
using Snowship.NResource;

namespace Snowship.NEntity
{
	public class BedComponent : IComponent, IBed
	{
		public float ComfortAmount { get; }
		public Human Occupant { get; private set; }

		private Entity entity;

		// The entity's anchor tile; null while it isn't in the world
		public Tile Tile => entity != null && entity.TryGet(out WorldLocationComponent worldLocation) ? worldLocation.Tile : null;

		public BedComponent(float comfortAmount)
		{
			ComfortAmount = comfortAmount;
		}

		public void StartSleeping(Human human)
		{
			if (Occupant != null && Occupant != human) {
				throw new InvalidOperationException($"{human.Name} tried to occupy Bed with existing occupant {Occupant.Name}");
			}
			Occupant = human;
		}

		public void StopSleeping()
		{
			Occupant = null;
		}

		public void OnAttach(Entity entity)
		{
			this.entity = entity;
		}

		public void OnDetach()
		{
			if (Occupant != null) {
				throw new InvalidOperationException($"Tried to remove Bed with occupant {Occupant.Name}");
			}
			entity = null;
		}
	}
}
