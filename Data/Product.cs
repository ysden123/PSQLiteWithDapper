using System;
using System.Collections.Generic;
using System.Text;

namespace PSQLiteWithDapper.Data
{
    public record Product
    {
        public Int64 Id { get; set; }
        public string? Name { get; set; }
    }
}
