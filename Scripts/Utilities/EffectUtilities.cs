using UnityEngine;

namespace Railcam2D {
    public static class EffectUtilities {

        // TODO: take into account follow axis when curved rail, as t does not look accurate

        public static float GetEffectedInterpolation(Effect[] effects, float t) {
            if (effects == null) {
                return t;
            }

            for (var i = 0; i < effects.Length; ++i) {
                var effect = effects[i];

                if (!effect.Active) {
                    continue;
                }

                var cP = Mathf.Clamp(effect.CameraPosition, 0, 1);
                var tP = Mathf.Clamp(effect.TargetPosition, 0, 1);

                t = Mathf.Clamp(t, 0, 1);

                if (t <= tP && tP != 0) {
                    t = cP * t / tP;
                } else {
                    t = cP + (1 - cP) * (t - tP) / (1 - tP);
                }
            }

            return Mathf.Clamp(t, 0, 1);
        }
    }
}
