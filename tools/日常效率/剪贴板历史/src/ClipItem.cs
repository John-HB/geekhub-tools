using System;
using System.Drawing;

namespace ClipboardHistory
{
    /// <summary>一条剪贴板记录（文本或图片）。</summary>
    internal class ClipItem
    {
        public DateTime Time;
        public bool IsImage;
        public string Text;        // 文本内容
        public string ImagePath;   // 图片 PNG 存储路径
        public string Preview;     // 列表预览文本
        public Bitmap Thumb;       // 内存缩略图（仅图片）
        public uint Hash;          // 用于与最新一条去重比较
    }
}
