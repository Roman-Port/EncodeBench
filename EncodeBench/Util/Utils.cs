using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Text;

namespace EncodeBench.Util
{
    static class Utils
    {
        public static TimeSpan CalculateEta(int processed, int totalCount, TimeSpan totalElapsed)
        {
            //Check
            if (processed == 0)
                return TimeSpan.Zero;

            //Calculate time per
            double timePer = totalElapsed.TotalMilliseconds / processed;

            //Multiply by remaining
            return TimeSpan.FromMilliseconds(timePer * (totalCount - processed));
        }
    }
}
