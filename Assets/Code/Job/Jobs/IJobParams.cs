using System;
using System.Collections.Generic;
using Snowship.NMap.NTile;
using Snowship.NSelection;
using UnityEngine;

namespace Snowship.NJob
{
	public interface IJobParams
	{
		List<Func<Tile, int, bool>> SelectionConditions => null;
		Sprite JobPreviewSprite => null;
		// Null uses the job definition's
		SelectionType? SelectionType => null;
		// Where the placement preview is drawn, from the tile's centre
		Vector2 PreviewOffset => Vector2.zero;

		int SetRotation(int rotation) {
			return 0;
		}

		void UpdateJobPreviewSprite() {
		}
	}
}
