using System.Text;

namespace SpecApp.Helpers
{
    public static class EncodingHelper
    {
        private static readonly Encoding Win1251 =
            CodePagesEncodingProvider.Instance.GetEncoding(1251)
            ?? throw new InvalidOperationException("Кодировка 1251 не поддерживается");

        public static string FromWin1251(byte[] bytes) => Win1251.GetString(bytes);
        public static byte[] ToWin1251(string str) => Win1251.GetBytes(str);
    }
}