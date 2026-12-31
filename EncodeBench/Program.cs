using ClosedXML.Excel;
using DocumentFormat.OpenXml.Office2010.ExcelAc;
using EncodeBench.Config;
using EncodeBench.Util;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading;

namespace EncodeBench
{
    internal class Program
    {
        private const int PROGRESS_WIDTH = 60;

        static int Main(string[] args)
        {
            try
            {
                //Get config path
                if (args.Length == 0)
                    throw new ManagedException("No config file specified. Specify it as the first argument.");

                //Load config
                ConfigFile info = LoadConfigFrom(args[0]);

                //Inflate into encoder tests
                List<EncoderTest> tests = new List<EncoderTest>();
                int[] parameters = new int[info.Parameters.Length];
                InflateConfigParameter(info, parameters, 0, tests);

                //Create progress bars
                Console.Clear();
                Console.ForegroundColor = ConsoleColor.White;
                Console.CursorVisible = false;
                CmdProgressBar progressStep = new CmdProgressBar(0, 0, PROGRESS_WIDTH, "Step Progress");
                progressStep.ProgressMax = tests.Count;
                CmdProgressBar progressTotal = new CmdProgressBar(0, 3, PROGRESS_WIDTH, "Total Progress");
                progressTotal.ProgressMax = tests.Count * 2;

                //Start running encoding
                Stopwatch stopwatch = new Stopwatch();
                stopwatch.Start();
                foreach (var t in tests)
                {
                    //Calculate ETA
                    TimeSpan eta = Utils.CalculateEta(progressStep.Progress, tests.Count, stopwatch.Elapsed);

                    //Set titles
                    progressStep.Text = $"Encoding {progressStep.Progress + 1}/{progressStep.ProgressMax}...ETA {eta:hh\\:mm\\:ss}...{t.Filename}";

                    //Create command line from template
                    string cmd = info.EncoderArgs
                        .Replace("{i}", info.SourceFilename)
                        .Replace("{o}", t.FullFilename);

                    //Set parameters
                    for (int i = 0; i < info.Parameters.Length; i++)
                    {
                        //First set basic numerical one
                        cmd = cmd.Replace("{" + i + "}", t.Parameters[i].ToString());

                        //Then set the full name
                        cmd = cmd.Replace("{" + info.Parameters[i].Name + "}", t.Parameters[i].ToString());
                    }

                    //Execute and get timing info
                    if (!TryEncodeVideo(info.EncoderPath, cmd, out Dictionary<string, TimeSpan> timing))
                        throw new ManagedException($"Encoder did not exit correctly with command: {info.EncoderPath} {cmd}");

                    //Extract user time and real time
                    if (!timing.TryGetValue("utime", out TimeSpan utime))
                        throw new ManagedException("Encoder did not output \"utime\". Was -benchmark specified?");
                    if (!timing.TryGetValue("rtime", out TimeSpan rtime))
                        throw new ManagedException("Encoder did not output \"rtime\". Was -benchmark specified?");

                    //Poke file for size
                    FileInfo fileInfo = new FileInfo(t.FullFilename);
                    if (!fileInfo.Exists)
                        throw new ManagedException($"Output file that should've been written does not exist: {t.FullFilename}");
                    long size = fileInfo.Length;

                    //Set info
                    t.Size = size;
                    t.RealTime = rtime;
                    t.UserTime = utime;

                    //Update progress
                    progressStep.Progress++;
                    progressTotal.Progress++;
                }

                //Reset for next step
                progressStep.Progress = 0;

                //Begin VMAF scoring
                WorkerThreadQueue<EncoderTest> vmafScorePool = new WorkerThreadQueue<EncoderTest>(8);
                vmafScorePool.AddRange(tests);
                vmafScorePool.ProcessItemCallback = (EncoderTest item, int threadIndex) =>
                {
                    //Process scoring
                    if (!TryVmafScore(info.EncoderPath, item.FullFilename, info.SourceFilename, out double score))
                        throw new ManagedException($"Failed to score file: {item.Filename}");

                    //Write score
                    item.Score = score;
                };
                vmafScorePool.Start();

                //While there are items update GUI
                while (true)
                {
                    //Check status here
                    bool done = vmafScorePool.Done;
                    int progress = vmafScorePool.ProcessedItems;
                    TimeSpan eta = vmafScorePool.Eta;

                    //Update
                    progressStep.Text = $"Scoring with VMAF {progress}/{tests.Count}...ETA {eta:hh\\:mm\\:ss}";
                    progressStep.Progress = progress;
                    progressTotal.Progress = tests.Count + progress;

                    //Check break
                    if (done)
                        break;

                    //Wait
                    Thread.Sleep(50);
                }

                //Join at end
                vmafScorePool.Join();

                //Set text
                progressStep.Text = "Writing output...";

                //Export
                ExportToExcel(tests.ToArray(), info.Parameters.Select(x => x.Name).ToArray(), info.OutputFile);

                //Clear
                ResetConsole();
                Console.WriteLine("Completed OK.");
                return 0;
            } catch (ManagedException ex)
            {
                ResetConsole();
                Console.ForegroundColor = ConsoleColor.Red;
                Console.WriteLine("Error: " + ex.Message);
                Console.ForegroundColor = ConsoleColor.White;
                return 1;
            } catch (Exception ex)
            {
                ResetConsole();
                Console.ForegroundColor = ConsoleColor.Red;
                Console.WriteLine("Unhandled exception: " + ex.Message + ex.StackTrace);
                Console.ForegroundColor = ConsoleColor.White;
                return 1;
            }
        }

        /// <summary>
        /// Clears console, enables cursor, and resets it to the top left.
        /// </summary>
        static void ResetConsole()
        {
            Console.Clear();
            Console.CursorVisible = true;
            Console.SetCursorPosition(0, 0);
        }

        /// <summary>
        /// Loads the config and validates it.
        /// </summary>
        /// <param name="filename"></param>
        static ConfigFile LoadConfigFrom(string filename)
        {
            //Read
            string configRaw;
            try
            {
                configRaw = File.ReadAllText(filename);
            }
            catch
            {
                throw new ManagedException("Failed to read config file text.");
            }

            //Parse
            ConfigFile info;
            try
            {
                info = JsonConvert.DeserializeObject<ConfigFile>(configRaw);
            }
            catch
            {
                throw new ManagedException("Failed to parse config file.");
            }

            //Validate
            if (info.SourceFilename == null)
                throw new ManagedException("Config field isn't set: source_filename");
            if (info.OutputDirectory == null)
                throw new ManagedException("Config field isn't set: output_dir");
            if (info.OutputExtension == null)
                throw new ManagedException("Config field isn't set: output_extension");
            if (info.OutputFile == null)
                throw new ManagedException("Config field isn't set: output_file");
            if (info.EncoderPath == null)
                throw new ManagedException("Config field isn't set: encoder_path");
            if (info.EncoderArgs == null)
                throw new ManagedException("Config field isn't set: encoder_args");
            if (info.Parameters == null)
                throw new ManagedException("Config field isn't set: parameters");
            if (info.Parameters.Length == 0)
                throw new ManagedException("No parameters are specified.");

            //Validate parameters
            for (int i = 0; i < info.Parameters.Length; i++)
            {
                if (info.Parameters[i].Name == null)
                    throw new ManagedException($"Parameter #{i + 1}: name is not set.");
                if (info.Parameters[i].Increment <= 0)
                    throw new ManagedException($"Parameter #{i + 1}: inc is invalid.");
            }

            return info;
        }

        /// <summary>
        /// Inflates the parameter specified.
        /// </summary>
        /// <param name="info"></param>
        /// <param name="firstParameterIndex"></param>
        /// <param name="tests"></param>
        static void InflateConfigParameter(ConfigFile info, int[] paramTable, int currentParameter, List<EncoderTest> tests)
        {
            //Get index of next parameter
            int nextParameter = currentParameter + 1;

            //Get the parameter info
            ConfigParameter p = info.Parameters[currentParameter];
            paramTable[currentParameter] = p.Min;
            while (paramTable[currentParameter] <= p.Max)
            {
                //Add next layer if there is one
                if (nextParameter < info.Parameters.Length)
                {
                    //Start next layer
                    InflateConfigParameter(info, paramTable, nextParameter, tests);
                } else
                {
                    //Copy parameter table
                    int[] currentParams = new int[paramTable.Length];
                    paramTable.CopyTo(currentParams, 0);

                    //This is the final layer; Add with this info
                    tests.Add(new EncoderTest(info, currentParams));
                }

                //Increment value
                paramTable[currentParameter] += p.Increment;
            }
        }

        /// <summary>
        /// Attempts to run ffmpeg and capture time emitted from it.
        /// </summary>
        /// <param name="ffmpegFilename"></param>
        /// <param name="cmd"></param>
        /// <param name="results"></param>
        /// <returns></returns>
        static bool TryEncodeVideo(string ffmpegFilename, string cmd, out Dictionary<string, TimeSpan> results)
        {
            //Start ffmpeg
            Process ffmpeg = Process.Start(new ProcessStartInfo
            {
                FileName = ffmpegFilename,
                Arguments = cmd,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true,
                WindowStyle = ProcessWindowStyle.Hidden
            });

            //Init
            results = new Dictionary<string, TimeSpan>();

            //Find benchmark lines
            string line = ffmpeg.StandardError.ReadLine();
            while (line != null)
            {
                //Check if benchmark
                if (line.StartsWith("bench: "))
                {
                    //Get parts
                    string[] parts = line.Substring("bench: ".Length).Split(' ');
                    foreach (var p in parts)
                    {
                        //Split by key/value
                        int delim = p.IndexOf('=');
                        if (delim == -1)
                            continue;
                        string key = p.Substring(0, delim);
                        string value = p.Substring(delim + 1);

                        //Parse as time
                        if (value.EndsWith("s") && double.TryParse(value.Substring(0, value.Length - 1), out double time))
                        {
                            //Remove key if already inserted
                            if (results.ContainsKey(key))
                                results.Remove(key);

                            //Add
                            results.Add(key, TimeSpan.FromSeconds(time));
                        }
                    }
                }

                //Read next line
                line = ffmpeg.StandardError.ReadLine();
            }

            //Make sure it has exited
            ffmpeg.WaitForExit();

            return ffmpeg.ExitCode == 0;
        }

        const string FFMPEG_VMAF_OUTPUT = "VMAF score: ";

        static bool TryVmafScore(string ffmpegFilename, string inputFilename, string referenceFilename, out double vmafScore)
        {
            //Start ffmpeg
            Process p = Process.Start(new ProcessStartInfo
            {
                FileName = ffmpegFilename,
                Arguments = $"-i \"{referenceFilename}\" -i \"{inputFilename}\" -lavfi \"[0:v]setpts=PTS-STARTPTS[reference]; [1:v]setpts=PTS-STARTPTS[distorted]; [distorted][reference]libvmaf=log_fmt=xml:n_threads=4\" -f null -",
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true,
                WindowStyle = ProcessWindowStyle.Hidden
            });

            //While running, scan for vmaf score
            string line = p.StandardError.ReadLine();
            vmafScore = 0;
            bool success = false;
            while (line != null)
            {
                //Check if it contains the vmaf score
                int scoreIndex = line.IndexOf(FFMPEG_VMAF_OUTPUT);
                if (scoreIndex != -1 && double.TryParse(line.Substring(scoreIndex + FFMPEG_VMAF_OUTPUT.Length), out vmafScore))
                    success = true;

                //Read next line
                line = p.StandardError.ReadLine();
            }

            //Make sure it has exited
            p.WaitForExit();

            return success;
        }

        private const string COLOR_SCALE_RED = "#F8696B";
        private const string COLOR_SCALE_YELLOW = "#FFEB84";
        private const string COLOR_SCALE_GREEN = "#48d46d";

        private const int COL_OFFSET_RTIME = 0;
        private const int COL_OFFSET_UTIME = 1;
        private const int COL_OFFSET_SIZE = 2;
        private const int COL_OFFSET_SCORE = 3;

        /// <summary>
        /// Writes the final EncoderTest list to an Excel table
        /// </summary>
        /// <param name="tests"></param>
        /// <param name="parameterNames"></param>
        static void ExportToExcel(EncoderTest[] tests, string[] parameterNames, string outputFilename)
        {
            using (var workbook = new XLWorkbook())
            {
                //Set up worksheet
                var worksheet = workbook.Worksheets.Add("Data");

                //Create headers in [parameters], real time, user time, size, vmaf, file
                int col = 1;
                foreach (var p in parameterNames)
                {
                    worksheet.Cell(1, col).Value = parameterNames[col - 1];
                    col++;
                }
                int afterParamsColumn = col;
                worksheet.Cell(1, col++).Value = "Real Time";
                worksheet.Cell(1, col++).Value = "User Time";
                worksheet.Cell(1, col++).Value = "Size";
                worksheet.Cell(1, col++).Value = "VMAF";
                worksheet.Cell(1, col++).Value = "File";

                //Add data
                int row = 2;
                foreach (var t in tests)
                {
                    //Export parameters
                    col = 1;
                    while (col < parameterNames.Length + 1)
                    {
                        worksheet.Cell(row, col).Value = t.Parameters[col - 1];
                        col++;
                    }

                    //Export other info
                    worksheet.Cell(row, col++).Value = t.RealTime.TotalSeconds;
                    worksheet.Cell(row, col++).Value = t.UserTime.TotalSeconds;
                    worksheet.Cell(row, col++).Value = t.Size / 1024.0 / 1024.0;
                    worksheet.Cell(row, col++).Value = t.Score;
                    var filenameCell = worksheet.Cell(row, col++);
                    filenameCell.Value = t.Filename;
                    filenameCell.SetHyperlink(new XLHyperlink(t.FullFilename));

                    //Increment row
                    row++;
                }

                //Make it into a table
                var table = worksheet.Range(1, 1, row - 1, col - 1).CreateTable();

                //Add conditional format rules
                //...for real time
                table.Column(afterParamsColumn + COL_OFFSET_RTIME).AddConditionalFormat().ColorScale()
                    .LowestValue(XLColor.FromHtml(COLOR_SCALE_GREEN))
                    .Midpoint(XLCFContentType.Percent, 50, XLColor.FromHtml(COLOR_SCALE_YELLOW))
                    .HighestValue(XLColor.FromHtml(COLOR_SCALE_RED));
                //...for user time
                table.Column(afterParamsColumn + COL_OFFSET_UTIME).AddConditionalFormat().ColorScale()
                    .LowestValue(XLColor.FromHtml(COLOR_SCALE_GREEN))
                    .Midpoint(XLCFContentType.Percent, 50, XLColor.FromHtml(COLOR_SCALE_YELLOW))
                    .HighestValue(XLColor.FromHtml(COLOR_SCALE_RED));
                //...for size
                table.Column(afterParamsColumn + COL_OFFSET_SIZE).AddConditionalFormat().ColorScale()
                    .LowestValue(XLColor.FromHtml(COLOR_SCALE_GREEN))
                    .Midpoint(XLCFContentType.Percent, 50, XLColor.FromHtml(COLOR_SCALE_YELLOW))
                    .HighestValue(XLColor.FromHtml(COLOR_SCALE_RED));
                //...for score
                table.Column(afterParamsColumn + COL_OFFSET_SCORE).AddConditionalFormat().ColorScale()
                    .LowestValue(XLColor.FromHtml(COLOR_SCALE_RED))
                    .Midpoint(XLCFContentType.Percent, 50, XLColor.FromHtml(COLOR_SCALE_YELLOW))
                    .HighestValue(XLColor.FromHtml(COLOR_SCALE_GREEN));

                //Auto-fit columns and save
                worksheet.Columns().AdjustToContents();
                workbook.SaveAs(outputFilename);
            }
        }
    }
}
