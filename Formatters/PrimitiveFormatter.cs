using MessagePack;
using SerializerFoundation;
using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace Formatters;

public class PrimitiveFormatter
{
    static void WritePrimitive(ref IWriteBuffer buffer, ref SerializeState state, object value)
    {
        state.Enter();

        state.Exit();
    }
}
