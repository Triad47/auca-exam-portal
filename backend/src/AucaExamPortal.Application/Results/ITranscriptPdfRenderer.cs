namespace AucaExamPortal.Application.Results;

public interface ITranscriptPdfRenderer
{
    byte[] Render(TranscriptDocumentDto transcript, string verificationUrl, string institutionName, byte[] logo);
}
