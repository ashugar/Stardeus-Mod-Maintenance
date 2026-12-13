using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;

namespace OrbotronUpgrade
{
    internal static class RecoveryBooleanProof
    {
        internal static RecoveryValue Not(RecoveryValue value) =>
            new RecoveryValue("boolean-not", null, value);
        internal static RecoveryValue And(RecoveryValue a, RecoveryValue b) =>
            new RecoveryValue("boolean-and", null, a, b);
        internal static RecoveryValue Or(RecoveryValue a, RecoveryValue b) =>
            new RecoveryValue("boolean-or", null, a, b);
        internal static RecoveryValue Equal(RecoveryValue a, RecoveryValue b) =>
            new RecoveryValue("ceq", null, a, b);
        internal static RecoveryValue Domain(IEnumerable<RecoveryPath> paths)
        {
            return Balanced("boolean-or",paths.Select(path=>Balanced("boolean-and",
                path.Conditions.Select(item=>item.True?item.Value:Not(item.Value)).ToArray())).ToArray());
        }
        internal static RecoveryValue ReturnValue(IEnumerable<RecoveryPath> paths)
        {
            return Balanced("boolean-or",paths.Select(path=>And(Domain(new[]{path}),
                path.Returned??RecoveryValue.Number(0))).ToArray());
        }
        private static RecoveryValue Balanced(string kind,RecoveryValue[] values)
        { return Balanced(kind,values,0,values.Length); }
        private static RecoveryValue Balanced(string kind,RecoveryValue[] values,int start,int count)
        {
            if(count==0)return RecoveryValue.Number(kind=="boolean-and"?1:0);
            if(count==1)return values[start];
            int half=count/2;
            return new RecoveryValue(kind,null,Balanced(kind,values,start,half),Balanced(kind,values,start+half,count-half));
        }
        private static bool Boolean(RecoveryValue value)
        {
            if (value.Kind.StartsWith("boolean-", StringComparison.Ordinal) ||
                value.Kind == "ceq" || value.Kind == "ne" || value.Kind == "cgt" ||
                value.Kind == "cgt.un" || value.Kind == "clt" || value.Kind == "clt.un" ||
                value.Kind == "contains") return true;
            if (value.Kind == "field") return ((FieldInfo)value.Data).FieldType == typeof(bool);
            if (value.Kind == "call") return value.Data is MethodInfo method && method.ReturnType == typeof(bool);
            return value.IsNumber(0) || value.IsNumber(1);
        }
        private static RecoveryValue Normalize(RecoveryValue value)
        {
            if (value.Kind == "ne") return Not(Normalize(Equal(value.Inputs[0], value.Inputs[1])));
            if (value.Kind == "ceq")
            {
                var a = RecoveryValue.Simplify(value.Inputs[0]); var b = RecoveryValue.Simplify(value.Inputs[1]);
                value=Equal(a,b);
                if (a.Same(b)) return RecoveryValue.Number(1);
                if (a.Kind == "number" && b.Kind == "number")
                    return RecoveryValue.Number(a.Same(b) ? 1 : 0);
                if (Boolean(a) && b.IsNumber(0)) return Not(Normalize(a));
                if (Boolean(b) && a.IsNumber(0)) return Not(Normalize(b));
                if (Boolean(a) && b.IsNumber(1)) return Normalize(a);
                if (Boolean(b) && a.IsNumber(1)) return Normalize(b);
                if (b.Kind == "null") return Not(Normalize(a));
                if (a.Kind == "null") return Not(Normalize(b));
            }
            if(value.Kind=="cgt.un" && value.Inputs[1].Kind=="null" &&
                (value.Inputs[0].Kind=="field" && !((FieldInfo)value.Inputs[0].Data).FieldType.IsValueType ||
                 value.Inputs[0].Kind=="call" && value.Inputs[0].Data is MethodInfo reference && !reference.ReturnType.IsValueType))
                return Normalize(value.Inputs[0]);
            if (value.Kind == "and" && Boolean(value.Inputs[0]) && Boolean(value.Inputs[1]))
                return And(Normalize(value.Inputs[0]), Normalize(value.Inputs[1]));
            if (value.Kind == "or" && Boolean(value.Inputs[0]) && Boolean(value.Inputs[1]))
                return Or(Normalize(value.Inputs[0]), Normalize(value.Inputs[1]));
            if (value.Kind == "boolean-not") return Not(Normalize(value.Inputs[0]));
            if (value.Kind == "boolean-and") return And(Normalize(value.Inputs[0]), Normalize(value.Inputs[1]));
            if (value.Kind == "boolean-or") return Or(Normalize(value.Inputs[0]), Normalize(value.Inputs[1]));
            if (value.Kind == "null") return RecoveryValue.Number(0);
            return value;
        }
        private static bool AtomSame(RecoveryValue a, RecoveryValue b) =>
            a.Same(b) || a.Kind == "ceq" && b.Kind == "ceq" &&
                a.Inputs[0].Same(b.Inputs[1]) && a.Inputs[1].Same(b.Inputs[0]);
        internal static bool Equivalent(RecoveryIl method, RecoveryValue a, RecoveryValue b)
        {
            a = Normalize(a); b = Normalize(b);
            var atoms = new List<RecoveryValue>();
            Collect(a, atoms); Collect(b, atoms);
            method.Require(atoms.Count <= 64, "boolean proof atom resource bound");
            var diagram = new Diagram(method, atoms);
            return diagram.Build(a) == diagram.Build(b);
        }
        // Reduced ordered decision diagrams prove equivalence for every assignment.
        private sealed class Diagram
        {
            private readonly RecoveryIl method;
            private readonly List<RecoveryValue> atoms;
            private readonly List<Tuple<int,int,int>> nodes = new List<Tuple<int,int,int>> {
                Tuple.Create(int.MaxValue,0,0), Tuple.Create(int.MaxValue,1,1)};
            private readonly Dictionary<Tuple<int,int,int>,int> unique = new Dictionary<Tuple<int,int,int>,int>();
            private readonly Dictionary<Tuple<bool,int,int>,int> applications = new Dictionary<Tuple<bool,int,int>,int>();
            private readonly Dictionary<int,int> negations = new Dictionary<int,int>();
            internal Diagram(RecoveryIl method, List<RecoveryValue> atoms) { this.method=method;this.atoms=atoms; }
            private int Node(int variable,int low,int high)
            {
                if(low==high)return low;
                var key=Tuple.Create(variable,low,high);
                if(unique.TryGetValue(key,out int old))return old;
                method.Require(nodes.Count<100000,"boolean decision-node resource bound");
                int value=nodes.Count;nodes.Add(key);unique.Add(key,value);return value;
            }
            internal int Build(RecoveryValue value)
            {
                if(value.Kind=="number")return value.IsNumber(0)?0:1;
                if(value.Kind=="boolean-not")return Negate(Build(value.Inputs[0]));
                if(value.Kind=="boolean-and")return Apply(true,Build(value.Inputs[0]),Build(value.Inputs[1]));
                if(value.Kind=="boolean-or")return Apply(false,Build(value.Inputs[0]),Build(value.Inputs[1]));
                int atom=atoms.FindIndex(a=>AtomSame(a,value));
                method.Require(atom>=0,"unresolved boolean atom");
                return Node(atom,0,1);
            }
            private int Negate(int value)
            {
                if(value<=1)return 1-value;
                if(negations.TryGetValue(value,out int old))return old;
                var node=nodes[value];
                int result=Node(node.Item1,Negate(node.Item2),Negate(node.Item3));
                negations.Add(value,result);return result;
            }
            private int Apply(bool and,int a,int b)
            {
                if(a==b)return a;
                if(and){if(a==0||b==0)return 0;if(a==1)return b;if(b==1)return a;}
                else{if(a==1||b==1)return 1;if(a==0)return b;if(b==0)return a;}
                if(a>b){int swap=a;a=b;b=swap;}
                var key=Tuple.Create(and,a,b);
                if(applications.TryGetValue(key,out int old))return old;
                method.Require(applications.Count<200000,"boolean decision-operation resource bound");
                int variable=Math.Min(nodes[a].Item1,nodes[b].Item1);
                int al=nodes[a].Item1==variable?nodes[a].Item2:a;
                int ah=nodes[a].Item1==variable?nodes[a].Item3:a;
                int bl=nodes[b].Item1==variable?nodes[b].Item2:b;
                int bh=nodes[b].Item1==variable?nodes[b].Item3:b;
                int result=Node(variable,Apply(and,al,bl),Apply(and,ah,bh));
                applications.Add(key,result);return result;
            }
        }
        private static void Collect(RecoveryValue value, List<RecoveryValue> atoms)
        {
            if (value.Kind == "number") return;
            if (value.Kind.StartsWith("boolean-", StringComparison.Ordinal))
            { foreach (var input in value.Inputs) Collect(input, atoms); return; }
            if (!atoms.Any(a => AtomSame(a, value))) atoms.Add(value);
        }
        private static bool Evaluate(RecoveryValue value, List<RecoveryValue> atoms, int assignment)
        {
            if (value.Kind == "number") return !value.IsNumber(0);
            if (value.Kind == "boolean-not") return !Evaluate(value.Inputs[0], atoms, assignment);
            if (value.Kind == "boolean-and") return Evaluate(value.Inputs[0], atoms, assignment) &&
                Evaluate(value.Inputs[1], atoms, assignment);
            if (value.Kind == "boolean-or") return Evaluate(value.Inputs[0], atoms, assignment) ||
                Evaluate(value.Inputs[1], atoms, assignment);
            int atom = atoms.FindIndex(a => AtomSame(a, value));
            return (assignment & (1 << atom)) != 0;
        }
    }
}
