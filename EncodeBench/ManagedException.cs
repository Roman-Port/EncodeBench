using System;
using System.Collections.Generic;
using System.Text;

namespace EncodeBench
{
    class ManagedException : Exception
    {
        public ManagedException(string message) : base(message) { }
    }
}
