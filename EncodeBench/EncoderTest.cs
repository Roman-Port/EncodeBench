using EncodeBench.Config;
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace EncodeBench
{
    /// <summary>
    /// Info about a particular encoder test.
    /// </summary>
    class EncoderTest
    {
        public EncoderTest(ConfigFile info, int[] parameters)
        {
            //Store parameters
            this.parameters = parameters;

            //Generate filename, starting with base
            filenamePrefix = info.OutputDirectory.TrimEnd('/').TrimEnd('\\') + Path.DirectorySeparatorChar;

            //Add prefix, if any
            filename = string.Empty;
            if (info.OutputPrefix != null && info.OutputPrefix.Length > 0)
            {
                filename += info.OutputPrefix;
                filename += "_";
            };

            //Add each parameter
            for (int i = 0; i < parameters.Length; i++)
            {
                //Add underscore for all but first
                if (i != 0)
                    filename += "_";

                //Add name and value
                filename += info.Parameters[i].Name;
                filename += parameters[i].ToString();
            }

            //Finally add extension
            filename += info.OutputExtension;
        }

        private readonly string filenamePrefix;
        private readonly string filename;
        private readonly int[] parameters;

        /// <summary>
        /// The full destination filename.
        /// </summary>
        public string FullFilename => filenamePrefix + filename;

        /// <summary>
        /// The filename itself.
        /// </summary>
        public string Filename => filename;

        /// <summary>
        /// Parameters specified.
        /// </summary>
        public int[] Parameters => parameters;

        /// <summary>
        /// The user time taken to encode across all threads.
        /// </summary>
        public TimeSpan UserTime { get; set; }

        /// <summary>
        /// The real time taken to encode.
        /// </summary>
        public TimeSpan RealTime { get; set; }

        /// <summary>
        /// The VMAF score
        /// </summary>
        public double Score { get; set; }

        /// <summary>
        /// The filesize
        /// </summary>
        public long Size { get; set; }
    }
}
