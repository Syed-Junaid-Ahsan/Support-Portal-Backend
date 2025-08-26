using System;
using System.Collections.Generic;

namespace TeknolojeSP.Models;

public partial class CommentAttachment
{
    public int Id { get; set; }

    public int CommentId { get; set; }

    public string FilePath { get; set; } = null!;

    public string FileName { get; set; } = null!;

    public string? ContentType { get; set; }

    public DateTimeOffset UploadedAt { get; set; }

    public virtual Comment Comment { get; set; } = null!;
}
