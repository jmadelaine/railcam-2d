using System.Diagnostics;

namespace Railcam2D {

    // TODO: delete this file!!!
    public static class TickUtilities {
        private static int frameBuffer = 60;
        private static float total;
        private static int count;
        private static Stopwatch sw = new Stopwatch();
        public static void StartTiming() {
            sw.Reset();
            sw.Start();
        }

        public static void StopTiming() {
            sw.Stop();
            if (frameBuffer > 0) {
                --frameBuffer;
            } else {
                ++count;
                total += sw.Elapsed.Ticks;
            }
        }

        public static float GetAverage() {
            if (count < 1) {
                return 0;
            }
            return total / count;
        }
    }
}
