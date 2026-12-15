using System;
using System.Collections.Generic;
using System.Linq;

namespace LTWeb_Nhom_2_QLBanVePTDL.Models
{
    // shortcut: đếm trong bộ nhớ của một máy chủ và mất khi web khởi động lại, chuyển sang CSDL hoặc cache chung khi chạy nhiều máy chủ.
    public class ChatGioiHan
    {
        private readonly int _soLuot;
        private readonly TimeSpan _khoang;
        private readonly Dictionary<string, Queue<DateTime>> _luot = new Dictionary<string, Queue<DateTime>>();

        public ChatGioiHan(int soLuot, TimeSpan khoang)
        {
            _soLuot = soLuot;
            _khoang = khoang;
        }

        public bool ChoPhep(string ip, DateTime now)
        {
            lock (_luot)
            {
                foreach (string cu in _luot.Where(x => now - x.Value.Last() >= _khoang).Select(x => x.Key).ToList())
                {
                    _luot.Remove(cu);
                }

                Queue<DateTime> cac;
                if (!_luot.TryGetValue(ip ?? "", out cac))
                {
                    cac = new Queue<DateTime>();
                    _luot[ip ?? ""] = cac;
                }

                while (cac.Count > 0 && now - cac.Peek() >= _khoang)
                {
                    cac.Dequeue();
                }
                if (cac.Count >= _soLuot)
                {
                    return false;
                }
                cac.Enqueue(now);
                return true;
            }
        }
    }
}
