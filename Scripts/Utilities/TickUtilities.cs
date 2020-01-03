using System.Diagnostics;

namespace Railcam2D {

    // TODO: delete this file!!!
    public static class TickUtilities {
        private static float total;
        private static int count;
        private static Stopwatch sw = new Stopwatch();
        public static void StartTiming() {
            sw.Reset();
            sw.Start();
        }

        public static void StopTiming() {
            sw.Stop();

            if (sw.Elapsed.Ticks < 300) {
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
