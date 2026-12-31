using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Text;

namespace EncodeBench.Config
{
    public class ConfigFile
    {
        /// <summary>
        /// Source media filename.
        /// </summary>
        [JsonProperty("source_filename")]
        public string SourceFilename { get; set; }

        /// <summary>
        /// Output directory.
        /// </summary>
        [JsonProperty("output_dir")]
        public string OutputDirectory { get; set; }

        /// <summary>
        /// Output filename extension, including the dot.
        /// </summary>
        [JsonProperty("output_extension")]
        public string OutputExtension { get; set; }

        /// <summary>
        /// Optional prefix on media written out.
        /// </summary>
        [JsonProperty("output_prefix")]
        public string OutputPrefix { get; set; }

        /// <summary>
        /// Output excel file.
        /// </summary>
        [JsonProperty("output_file")]
        public string OutputFile { get; set; }

        /// <summary>
        /// The filename to ffmpeg.
        /// </summary>
        [JsonProperty("encoder_path")]
        public string EncoderPath { get; set; }

        /// <summary>
        /// Command-line for the encoder. Uses the following as templates:
        /// {i} : Input filename (no quotes)
        /// {o} : Output filename (no quotes)
        /// {0} : The argument, and {1}, {2} etc
        /// {arg_name} : The argument name
        /// </summary>
        [JsonProperty("encoder_args")]
        public string EncoderArgs { get; set; }

        /// <summary>
        /// Parameters to use.
        /// </summary>
        [JsonProperty("parameters")]
        public ConfigParameter[] Parameters { get; set; }
    }
}
