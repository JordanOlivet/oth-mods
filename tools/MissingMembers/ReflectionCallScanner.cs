using System;
using System.Collections.Generic;
using System.Linq;
using Mono.Cecil;
using Mono.Cecil.Cil;

namespace OthMods.MissingMembers;

/// <summary>
/// Finds the game members a method names through reflection: a typeof and a constant string passed to Harmony's
/// AccessTools or to Type.GetType. It follows the evaluation stack through the method body, keeping only the
/// constants. Where paths join, a value two paths disagree on is unknown; what a backward branch carries is not followed.
/// </summary>
internal sealed class ReflectionCallScanner
{
    private readonly ReflectionTargets targets;

    public ReflectionCallScanner(ReflectionTargets targets) => this.targets = targets;

    public void Scan(MethodDefinition method)
    {
        if (!method.HasBody)
            return;
        MethodBody body = method.Body;
        HashSet<Instruction> handlerStarts = body.ExceptionHandlers
            .Where(h => h.HandlerType is ExceptionHandlerType.Catch or ExceptionHandlerType.Filter)
            .SelectMany(h => h.FilterStart is null ? new[] { h.HandlerStart } : new[] { h.HandlerStart, h.FilterStart })
            .ToHashSet();
        string location = Location(method);
        // The stack each forward branch carries to its target, merged when several reach it.
        var incoming = new Dictionary<Instruction, List<StackValue>>();
        var stack = new List<StackValue>();
        bool fallsThrough = true;
        foreach (Instruction instruction in body.Instructions)
        {
            if (incoming.Remove(instruction, out List<StackValue>? branched))
                stack = fallsThrough ? Merge(stack, branched) : branched;
            else if (!fallsThrough)
                stack = new List<StackValue>();
            if (handlerStarts.Contains(instruction))
                stack = new List<StackValue> { StackValue.Unknown };
            Step(instruction, stack, location);
            foreach (Instruction target in Targets(instruction))
                incoming[target] = incoming.TryGetValue(target, out List<StackValue>? other) ? Merge(other, stack) : new List<StackValue>(stack);
            fallsThrough = instruction.OpCode.FlowControl is not (FlowControl.Branch or FlowControl.Return or FlowControl.Throw);
        }
    }

    /// <summary>Where two paths join, a value is known only when both carry the same one.</summary>
    private static List<StackValue> Merge(List<StackValue> first, List<StackValue> second) =>
        first.Count == second.Count
            ? first.Zip(second, (a, b) => a == b ? a : StackValue.Unknown).ToList()
            : first.Select(_ => StackValue.Unknown).ToList();

    private static Instruction[] Targets(Instruction instruction) => instruction.Operand switch
    {
        Instruction target => new[] { target },
        Instruction[] cases => cases,
        _ => Array.Empty<Instruction>(),
    };

    public static string Location(MethodDefinition method) => $"{method.DeclaringType.FullName}.{method.Name}";

    private void Step(Instruction instruction, List<StackValue> stack, string location)
    {
        OpCode code = instruction.OpCode;
        if (code == OpCodes.Ldstr)
        {
            stack.Add(new StackValue(null, (string)instruction.Operand));
            return;
        }
        if (code == OpCodes.Ldtoken && instruction.Operand is TypeReference token)
        {
            stack.Add(new StackValue(token, null));
            return;
        }
        if (code == OpCodes.Dup)
        {
            stack.Add(stack.Count > 0 ? stack[^1] : StackValue.Unknown);
            return;
        }
        if (code.Code is Code.Call or Code.Callvirt or Code.Newobj)
        {
            var called = (MethodReference)instruction.Operand;
            int count = called.Parameters.Count + (called.HasThis && code.Code != Code.Newobj ? 1 : 0);
            List<StackValue> arguments = Pop(stack, count);
            if (code.Code != Code.Newobj && IsGetTypeFromHandle(called))
            {
                stack.Add(arguments[0]);
                return;
            }
            targets.Recognize(called, arguments, location);
            if (code.Code == Code.Newobj || called.ReturnType.MetadataType != MetadataType.Void)
                stack.Add(StackValue.Unknown);
            return;
        }
        if (code.StackBehaviourPop == StackBehaviour.PopAll)
            stack.Clear();
        else
            Pop(stack, PopCount(instruction));
        for (int pushed = PushCount(instruction); pushed > 0; pushed--)
            stack.Add(StackValue.Unknown);
    }

    private static bool IsGetTypeFromHandle(MethodReference called) =>
        called.Name == "GetTypeFromHandle" && called.DeclaringType.FullName == "System.Type";

    private static List<StackValue> Pop(List<StackValue> stack, int count)
    {
        var popped = new List<StackValue>(count);
        for (int i = 0; i < count; i++)
        {
            if (stack.Count == 0)
            {
                popped.Add(StackValue.Unknown);
                continue;
            }
            popped.Add(stack[^1]);
            stack.RemoveAt(stack.Count - 1);
        }
        popped.Reverse();
        return popped;
    }

    private static int PopCount(Instruction instruction) => instruction.OpCode.StackBehaviourPop switch
    {
        StackBehaviour.Pop0 => 0,
        StackBehaviour.Pop1 or StackBehaviour.Popi or StackBehaviour.Popref => 1,
        StackBehaviour.Popi_popi_popi or StackBehaviour.Popref_popi_popi or StackBehaviour.Popref_popi_popi8
            or StackBehaviour.Popref_popi_popr4 or StackBehaviour.Popref_popi_popr8 or StackBehaviour.Popref_popi_popref => 3,
        StackBehaviour.Varpop => VarPopCount(instruction),
        _ => 2,
    };

    private static int VarPopCount(Instruction instruction) => instruction.Operand switch
    {
        // calli: the arguments, the target when it has one, and the function pointer.
        CallSite site => site.Parameters.Count + (site.HasThis ? 1 : 0) + 1,
        // ret: its value, if any; the stack is dropped after it anyway.
        _ => 0,
    };

    private static int PushCount(Instruction instruction) => instruction.OpCode.StackBehaviourPush switch
    {
        StackBehaviour.Push0 => 0,
        StackBehaviour.Push1_push1 => 2,
        StackBehaviour.Varpush => instruction.Operand is CallSite site && site.ReturnType.MetadataType != MetadataType.Void ? 1 : 0,
        _ => 1,
    };
}
