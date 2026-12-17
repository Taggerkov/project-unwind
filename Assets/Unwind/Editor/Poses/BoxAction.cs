namespace Unwind.Editor.Poses
{
    /// <summary>A button of the box actions row.</summary>
    internal enum BoxAction
    {
        /// <summary>No button pressed.</summary>
        None,

        /// <summary>Copy the boxes of a pose picked by id.</summary>
        CopyFrom,

        /// <summary>Copy the boxes of the previous pose in the block.</summary>
        CopyPrevious,

        /// <summary>Save the bones and boxes into the current id.</summary>
        Save,

        /// <summary>Copy the boxes of the next pose in the block.</summary>
        CopyNext,

        /// <summary>Remove every box.</summary>
        Clear,
    }
}
