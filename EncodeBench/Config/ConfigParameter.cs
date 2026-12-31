using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Text;

namespace EncodeBench.Config
{
    /// <summary>
    /// Parameter to test.
    /// </summary>
    public class ConfigParameter
    {
        /// <summary>
        /// The name to use in the filename and export
        /// </summary>
        [JsonProperty("name")]
        public string Name { get; set; }

        /// <summary>
        /// Inclusive minimum value.
        /// </summary>
        [JsonProperty("min")]
        public int Min { get; set; }

        /// <summary>
        /// Inclusive maximum value.
        /// </summary>
        [JsonProperty("max")]
        public int Max { get; set; }

        /// <summary>
        /// Amount to increment by
        /// </summary>
        [JsonProperty("inc")]
        public int Increment { get; set; } = 1;
    }
}
