using System;
using System.Collections.Generic;
using Snowship.NUtilities;
using UnityEngine;

namespace Snowship.NResource
{
	public class Resource
	{
		public readonly EResource type;
		public string name; // Can't be readonly

		public readonly ResourceGroup.ResourceGroupEnum groupType;

		public readonly HashSet<ResourceClassEnum> classes;

		public readonly int weight;
		public readonly int volume;

		public readonly int price;

		public Sprite image; // Can't be readonly

		// Fuel
		public readonly int fuelEnergy;

		// World Amounts TODO Make into `public int WorldTotalAmount { get; private set; }`
		private int worldTotalAmount;
		private int colonistsTotalAmount;
		private int containerTotalAmount;
		private int unreservedContainerTotalAmount;
		private int availableAmount;

		public event Action<int> OnWorldTotalAmountChanged;
		public event Action<int> OnColonistsTotalAmountChanged;
		public event Action<int> OnContainerTotalAmountChanged;
		public event Action<int> OnUnreservedContainerTotalAmountChanged;
		public event Action<int> OnAvailableAmountChanged;

		public enum ResourceClassEnum
		{
			Food,
			Craftable,
			Fuel,
			Clothing,
			Bag
		}

		public Resource(
			EResource type,
			ResourceGroup.ResourceGroupEnum groupType,
			HashSet<ResourceClassEnum> classes,
			int weight,
			int volume,
			int price,
			int fuelEnergy
		) {
			this.type = type;
			name = StringUtilities.SplitByCapitals(type.ToString());

			this.groupType = groupType;

			this.classes = classes;

			this.weight = weight;
			this.volume = volume;

			this.price = price;

			image = UnityEngine.Resources.Load<Sprite>(@"Sprites/Resources/" + name + "/" + name.Replace(' ', '-') + "-base");

			// Fuel
			this.fuelEnergy = fuelEnergy;
		}

		protected Resource() {
		}

		public int GetWorldTotalAmount() {
			return worldTotalAmount;
		}

		public void SetWorldTotalAmount(int worldTotalAmount) {
			if (this.worldTotalAmount == worldTotalAmount) {
				return;
			}

			this.worldTotalAmount = worldTotalAmount;
			OnWorldTotalAmountChanged?.Invoke(worldTotalAmount);
		}

		public void AddToWorldTotalAmount(int amount) {
			SetWorldTotalAmount(GetWorldTotalAmount() + amount);
		}

		public int GetColonistsTotalAmount() {
			return colonistsTotalAmount;
		}

		public void SetColonistsTotalAmount(int colonistsTotalAmount) {
			if (this.colonistsTotalAmount == colonistsTotalAmount) {
				return;
			}

			this.colonistsTotalAmount = colonistsTotalAmount;
			OnColonistsTotalAmountChanged?.Invoke(colonistsTotalAmount);
		}

		public void AddToColonistsTotalAmount(int amount) {
			SetColonistsTotalAmount(GetColonistsTotalAmount() + amount);
		}

		public int GetContainerTotalAmount() {
			return containerTotalAmount;
		}

		public void SetContainerTotalAmount(int containerTotalAmount) {
			if (this.containerTotalAmount == containerTotalAmount) {
				return;
			}

			this.containerTotalAmount = containerTotalAmount;
			OnContainerTotalAmountChanged?.Invoke(containerTotalAmount);
		}

		public void AddToContainerTotalAmount(int amount) {
			SetContainerTotalAmount(GetContainerTotalAmount() + amount);
		}

		public int GetUnreservedContainerTotalAmount() {
			return unreservedContainerTotalAmount;
		}

		public void SetUnreservedContainerTotalAmount(int unreservedContainerTotalAmount) {
			if (this.unreservedContainerTotalAmount == unreservedContainerTotalAmount) {
				return;
			}

			this.unreservedContainerTotalAmount = unreservedContainerTotalAmount;
			OnUnreservedContainerTotalAmountChanged?.Invoke(unreservedContainerTotalAmount);
		}

		public void AddToUnreservedContainerTotalAmount(int amount) {
			SetUnreservedContainerTotalAmount(GetUnreservedContainerTotalAmount() + amount);
		}

		public void SetAvailableAmount(int availableAmount) {
			if (this.availableAmount == availableAmount) {
				return;
			}

			this.availableAmount = availableAmount;
			OnAvailableAmountChanged?.Invoke(availableAmount);
		}

		public void CalculateAvailableAmount() {
			availableAmount = GetColonistsTotalAmount() + GetUnreservedContainerTotalAmount();
		}

		public int GetAvailableAmount() {
			return availableAmount;
		}

		public bool IsResourceInClass(ResourceClassEnum resourceClass) {
			return classes.Contains(resourceClass);
		}


	}
}
