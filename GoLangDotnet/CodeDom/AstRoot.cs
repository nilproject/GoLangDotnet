using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace GoLangDotnet.CodeDom;

public class AstRoot
{
    public IList<CodeNode> Children { get; } = new List<CodeNode>();

    public Package? Package { get; private set; }
}
