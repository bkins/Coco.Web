namespace Coco.Web.Models;

public enum OperationStage
{
    Unknown
  , Starting
  , Chunking
  , EmbeddingStart
  , EmbeddingProgress
  , EmbeddingComplete
  , EmbeddingError
  , VectorStorage
  , Aggregating
  , Validating
  , Completed
  , Error
  , Searching
  , FoundContext
  , Filtered
  , Batched
  , Scanning
  , Combining
  , Checking
  , Skipped
  , ProcessingBatch
  , BatchComplete
  , UserMessage
  , ConversationComplete
  , ConversationResume
  , ConversationStart
  , Warning
   , ModelProviderProgress
   , Telemetry
   , OllamaService
   , RagProgress
}   
