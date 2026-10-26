import { gql } from 'apollo-angular';

export const MARK_ESSAY_RESPONSE = gql`
  mutation MarkEssayResponse($input: MarkEssayResponseCommandInput!) {
    markEssayResponse(input: $input) {
      awardedScore
      maximumScore
      wordCount
      withinExpectedLength
      criteria {
        criterion
        pointsAvailable
        pointsAwarded
        met
        evidence
      }
      feedbackForCandidate
      rationaleForExaminer
      confidence
      needsHumanReview
      reviewReasons
      flags
    }
  }
`;
