using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace DTX01_NGWorkStation
{
    public class StationInfo
    {
        public int Id { get; set; }
        public string Name { get; set; } = "";
        public bool HasNG { get; set; }

        // 哪些 SN 需要輸入
        public bool NeedCellSN { get; set; }
        public bool NeedCorePackSN { get; set; }
        public bool NeedPcbaSN { get; set; }
        public bool NeedLabelSN { get; set; }
    }

    public sealed class NgReason
    {
        public Guid Id { get; set; } = Guid.NewGuid();
        public string Station { get; set; } = "";   // 工站名
        public string Code { get; set; } = "";      // 缺陷代碼(可選)
        public string Reason { get; set; } = "";    // NG原因描述
        public bool Enabled { get; set; } = true;   // 是否啟用
    }

    public sealed class NgReasonStore
    {
        private readonly string _path;
        private readonly JsonSerializerOptions _opt = new JsonSerializerOptions
        {
            WriteIndented = true,
            DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
        };

        public List<NgReason> Items { get; private set; } = new List<NgReason>();

        public NgReasonStore(string path = "ng_reasons.json")
        {
            _path = path;
        }

        public void Load()
        {
            if (!File.Exists(_path)) { Items = new List<NgReason>(); Save(); return; }
            var json = File.ReadAllText(_path);
            Items = JsonSerializer.Deserialize<List<NgReason>>(json) ?? new List<NgReason>();
        }

        public void Save()
        {
            var json = JsonSerializer.Serialize(Items, _opt);
            File.WriteAllText(_path, json);
        }

        public void Add(NgReason item)
        {
            Items.Add(item);
            Save();
        }

        public void Update(NgReason item)
        {
            var idx = Items.FindIndex(x => x.Id == item.Id);
            if (idx >= 0) Items[idx] = item;
            Save();
        }

        public void Delete(Guid id)
        {
            Items.RemoveAll(x => x.Id == id);
            Save();
        }
    }
}
