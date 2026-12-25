using Ceres.Graph;
using System.Collections.Generic;
using Ceres.Annotations;
using System;

namespace Ceres.Flow.Utilities
{
    [Serializable]
    public abstract class FlowNode_ListMutationT<T> : FlowNode
    {
        [InputPort(true), CeresLabel("List"), HideInGraphEditor]
        public CeresPort<IList<T>> list;
    }
}
