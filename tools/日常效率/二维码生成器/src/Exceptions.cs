using System;

namespace QRCoder.Exceptions
{
    public class DataTooLongException : Exception
    {
        public DataTooLongException(string message) : base(message) { }
        public DataTooLongException(string message, Exception inner) : base(message, inner) { }
        public DataTooLongException(string eccLevel, string encoding, int version, int maxSize) : base(string.Format("The amount of data to be encoded is too long for ecclevel={0}, encoding={1}, version={2}, max size={3}.", eccLevel, encoding, version, maxSize)) { }
        public DataTooLongException(string eccLevel, string encoding, int maxSize) : base(string.Format("The amount of data to be encoded is too long for ecclevel={0}, encoding={1}, max size={2}.", eccLevel, encoding, maxSize)) { }
    }
}
