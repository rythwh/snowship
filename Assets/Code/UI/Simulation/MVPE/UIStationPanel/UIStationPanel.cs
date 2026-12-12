using Snowship.NEntity;

namespace Snowship.NUI
{
	// A crafting station's orders, recipes and fuels. Opened by selecting a built station (StationSelectionService).
	public class UIStationPanel : UIConfig<UIStationPanelView, UIStationPanelPresenter, UIStationPanelParameters>
	{
	}

	public class UIStationPanelParameters : IUIParameters
	{
		public readonly CraftingComponent Station;

		public UIStationPanelParameters(CraftingComponent station) {
			Station = station;
		}
	}
}
