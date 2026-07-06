using System;
using System.Security.Cryptography;
using System.Text;

namespace ExamClient.Utils
{
    /// <summary>
    /// 试卷密文客户端解密（与后端 AESUtil 对应）。
    /// 选项/答案：AES-128-CBC/PKCS7，密钥为字面量(默认 validateKey)，IV 取密文前16字节。
    /// 题干：AES-128-ECB/PKCS7，密钥为后端由导入口令经 Java SHA1PRNG 派生的 16 字节，
    ///       此处以 Base64 形式配置在 App.config 的 StemDecryptKey（留空=不解密，原样返回）。
    /// </summary>
    public static class PaperCrypto
    {
        // 后端硬编码的选项/答案密钥（AESUtil.validateKey）
        public static string OptionKey { get; set; } =
            System.Configuration.ConfigurationManager.AppSettings["OptionDecryptKey"]
            ?? "UQXHMqFAeIIG39Gw";

        public static string StemKey { get; set; } =
            System.Configuration.ConfigurationManager.AppSettings["StemDecryptKey"] ?? "";

        /// <summary>解密选项/答案（CBC）。失败则原样返回，避免影响展示。</summary>
        public static string DecryptOption(string cipherBase64)
        {
            if (!LooksEncrypted(cipherBase64)) return cipherBase64;
            try
            {
                byte[] all = Convert.FromBase64String(cipherBase64);
                if (all.Length <= 16) return cipherBase64;
                byte[] iv = new byte[16];
                byte[] cipher = new byte[all.Length - 16];
                Array.Copy(all, 0, iv, 0, 16);
                Array.Copy(all, 16, cipher, 0, cipher.Length);

                using (var aes = Aes.Create())
                {
                    aes.Key = Encoding.UTF8.GetBytes(OptionKey);
                    aes.IV = iv;
                    aes.Mode = CipherMode.CBC;
                    aes.Padding = PaddingMode.PKCS7;
                    using (var dec = aes.CreateDecryptor())
                        return Encoding.UTF8.GetString(dec.TransformFinalBlock(cipher, 0, cipher.Length));
                }
            }
            catch { return cipherBase64; }
        }

        /// <summary>解密题干（ECB）。StemKey 为后端派生密钥的 Base64，留空则原样返回。</summary>
        public static string DecryptStem(string cipherBase64)
        {
            if (string.IsNullOrEmpty(StemKey) || !LooksEncrypted(cipherBase64)) return cipherBase64;
            try
            {
                byte[] cipher = Convert.FromBase64String(cipherBase64);
                byte[] key = Convert.FromBase64String(StemKey);
                using (var aes = Aes.Create())
                {
                    aes.Key = key;
                    aes.Mode = CipherMode.ECB;
                    aes.Padding = PaddingMode.PKCS7;
                    using (var dec = aes.CreateDecryptor())
                        return Encoding.UTF8.GetString(dec.TransformFinalBlock(cipher, 0, cipher.Length));
                }
            }
            catch { return cipherBase64; }
        }

        /// <summary>判断字符串是否像 Base64 密文（仅含 Base64 字符、长度足够、无中文/空格）。</summary>
        public static bool LooksEncrypted(string s)
        {
            if (string.IsNullOrWhiteSpace(s) || s.Length < 16) return false;
            foreach (char c in s)
            {
                if (!((c >= 'A' && c <= 'Z') || (c >= 'a' && c <= 'z') ||
                      (c >= '0' && c <= '9') || c == '+' || c == '/' || c == '='))
                    return false;
            }
            return true;
        }
    }
}
