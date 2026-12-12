using System;
using Cysharp.Threading.Tasks;

namespace Snowship.NUI
{
	// One fuel tile: click to allow or forbid it; the number is the order fuels burn in
	public class UIStationFuelElement : UIElement<UIStationFuelElementComponent>
	{
		public readonly string FuelId;
		private readonly UIStationIngredient fuel;

		public event Action<string> OnClicked;

		public UIStationFuelElement(string fuelId, UIStationIngredient fuel) {
			FuelId = fuelId;
			this.fuel = fuel;
		}

		protected override UniTask OnCreate() {
			Component.SetFuel(fuel.Sprite, fuel.Name);
			Component.OnClicked += Clicked;
			return UniTask.CompletedTask;
		}

		protected override void OnClose() {
			Component.OnClicked -= Clicked;
			base.OnClose();
		}

		// burnOrder: 1 burns first; 0 when the fuel isn't allowed
		public void SetBurnOrder(int burnOrder) {
			Component.SetBurnOrder(burnOrder);
		}

		private void Clicked() {
			OnClicked?.Invoke(FuelId);
		}
	}
}
