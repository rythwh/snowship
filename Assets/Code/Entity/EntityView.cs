using Snowship.NMap.NTile;
using Snowship.NUtilities;
using UnityEngine;

namespace Snowship.NEntity
{
	public class EntityView : MonoBehaviour
	{
		private const float BlueprintAlpha = 0.5f;

		private Entity entity;
		private SpriteRenderer spriteRenderer;
		private Tile tile;
		private float alpha = 1f;
		private Color appliedTileColour;

		public void Initialize(Entity entity)
		{
			this.entity = entity;
			spriteRenderer = GetComponent<SpriteRenderer>();
			if (spriteRenderer == null) {
				spriteRenderer = gameObject.AddComponent<SpriteRenderer>();
			}
			// Same as legacy ObjectInstance: floors draw under objects
			int layer = entity.TryGet(out BuildingComponent building) ? building.Layer : BuildingComponent.ObjectLayer;
			spriteRenderer.sortingOrder = (int)SortingOrder.Object + layer;

			entity.OnComponentsChanged += OnComponentsChanged;
			UpdateView();
		}

		private void OnComponentsChanged(Entity _)
		{
			UpdateView();
		}

		public void UpdateView()
		{
			if (entity == null) return;

			Vector3 pivotOffset = Vector3.zero;
			if (entity.TryGet(out RenderingComponent rendering)) {
				spriteRenderer.sprite = EntitySprites.GetSprite(entity);

				if (spriteRenderer.sprite != null) {
					float pixelsPerUnit = spriteRenderer.sprite.pixelsPerUnit;
					float height = spriteRenderer.sprite.rect.height / pixelsPerUnit;
					float width = spriteRenderer.sprite.rect.width / pixelsPerUnit;

					Vector2 actualPivot = spriteRenderer.sprite.pivot / spriteRenderer.sprite.rect.size;

					float offsetX = (rendering.PivotX - actualPivot.x) * width;
					float offsetY = (rendering.PivotY - actualPivot.y) * height;

					pivotOffset = new Vector3(-offsetX, -offsetY, 0);
				}
			}

			if (entity.TryGet(out WorldLocationComponent location)) {
				// Rotation is drawn by picking the rotation's sprite (ESpriteMode.Rotations), as legacy objects do, not by turning the transform
				transform.position = new Vector3(location.Tile.PositionGrid.x + 0.5f, location.Tile.PositionGrid.y + 0.5f, 0) + pivotOffset;
			}

			tile = location?.Tile;
			alpha = entity.TryGet(out BlueprintMarkerComponent _) ? BlueprintAlpha : 1f;
			ApplyTileColour();
		}

		// Legacy objects take their tile's light colour in Tile.SetColour; follow the tile the same way
		private void LateUpdate()
		{
			if (tile != null && tile.sr.color != appliedTileColour) {
				ApplyTileColour();
			}
		}

		private void ApplyTileColour()
		{
			appliedTileColour = tile != null ? tile.sr.color : Color.white;
			spriteRenderer.color = new Color(appliedTileColour.r, appliedTileColour.g, appliedTileColour.b, alpha);
		}

		private void OnDestroy()
		{
			if (entity != null) {
				entity.OnComponentsChanged -= OnComponentsChanged;
			}
		}
	}
}
