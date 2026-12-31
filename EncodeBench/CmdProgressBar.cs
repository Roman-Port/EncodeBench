using System;
using System.Collections.Generic;
using System.Text;

namespace EncodeBench
{
    /// <summary>
    /// A progress bar on the command line.
    /// </summary>
    class CmdProgressBar
    {
        public CmdProgressBar(int x, int y, int width, string text)
        {
            //Set
            this.x = x;
            this.y = y;
            this.width = width;
            this.text = text;

            //Reset
            RedrawText();
            RedrawBar();
        }

        private readonly int x;
        private readonly int y;
        private readonly int width;

        private string text;
        private int progress;
        private int max;

        public string Text
        {
            get => text;
            set
            {
                text = value;
                RedrawText();
            }
        }

        public int Progress
        {
            get => progress;
            set
            {
                progress = value;
                RedrawBar();
            }
        }

        public int ProgressMax
        {
            get => max;
            set
            {
                max = value;
                RedrawBar();
            }
        }

        private void RedrawText()
        {
            //Make text fit exactly
            string drawnText;
            if (text != null && text.Length == width)
            {
                drawnText = text;
            } else if (text != null && text.Length > width)
            {
                drawnText = text.Substring(0, width);
            } else if (text != null && text.Length < width)
            {
                drawnText = text.PadRight(width, ' ');
            } else
            {
                drawnText = string.Empty.PadRight(width, ' ');
            }

            //Render
            Console.SetCursorPosition(x, y);
            Console.Write(drawnText);
        }

        private void RedrawBar()
        {
            //Calculate progress
            double percent = 0;
            if (max != 0)
                percent = (double)progress / (double)max;
            if (percent < 0)
                percent = 0;
            if (percent > 1)
                percent = 1;

            //Convert to number of characters
            int charCount = (int)(percent * (width - 2));

            //Create bar
            char[] temp = new char[width];
            temp[0] = '[';
            temp[temp.Length - 1] = ']';

            //Fill bar
            for (int i = 0; i < width - 2; i++)
            {
                char c = ' ';
                if (i == charCount)
                    c = '>';
                else if (i < charCount)
                    c = '=';
                temp[i + 1] = c;
            }

            //Render
            Console.SetCursorPosition(x, y + 1);
            Console.Write(new string(temp));
        }
    }
}
