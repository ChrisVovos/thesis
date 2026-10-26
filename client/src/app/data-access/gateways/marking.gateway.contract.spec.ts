import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { InMemoryCache } from '@apollo/client/core';
import {
  APOLLO_TESTING_CACHE,
  ApolloTestingController,
  ApolloTestingModule,
} from 'apollo-angular/testing';
import { firstValueFrom } from 'rxjs';
import type {
  EssayMarkingProposal,
  EssayMarkingRequest,
} from '../../shared/models/marking.models';
import { GraphQlMarkingGateway } from '../graphql/graphql-marking.gateway';
import { MARK_ESSAY_RESPONSE } from '../graphql/marking.documents';
import { RestMarkingGateway } from '../rest/rest-marking.gateway';
import { MarkingGateway } from './marking.gateway';

/**
 * The shared contract suite for {@link MarkingGateway}.
 *
 * Both implementations are fed the wire format their own transport produces — PascalCase enum names
 * over REST, CONSTANT_CASE over GraphQL — and must yield the same proposal, because the launch page
 * pre-fills the "Award points" field from whichever one is active.
 */
describe('MarkingGateway contract', () => {
  const request: EssayMarkingRequest = {
    examId: '018f0d4f-0000-7000-8000-000000000010',
    examItemId: '018f0d4f-0000-7000-8000-000000000011',
    candidateResponse: 'Suppose the square root of two equals p/q in lowest terms.',
  };

  const expectedProposal: EssayMarkingProposal = {
    awardedScore: 3.5,
    maximumScore: 5,
    wordCount: 71,
    withinExpectedLength: false,
    criteria: [
      {
        criterion: 'Sets up the assumption that the root equals a fraction in lowest terms.',
        pointsAvailable: 1.5,
        pointsAwarded: 1.5,
        met: 'Fully',
        evidence: 'Quoted.',
      },
      {
        criterion: 'Derives that both the numerator and the denominator must be even.',
        pointsAvailable: 2.5,
        pointsAwarded: 1.5,
        met: 'Partially',
        evidence: 'q even is only asserted.',
      },
      {
        criterion: 'Names the contradiction with the lowest-terms assumption.',
        pointsAvailable: 1,
        pointsAwarded: 0.5,
        met: 'NotMet',
        evidence: 'States a contradiction but not what it contradicts.',
      },
    ],
    feedbackForCandidate: 'Show why q is even as well.',
    rationaleForExaminer: 'Weighted 1.5 / 2.5 / 1.',
    confidence: 'High',
    needsHumanReview: false,
    reviewReasons: [],
    flags: ['TooShort'],
  };

  describe('REST implementation', () => {
    let gateway: MarkingGateway;
    let http: HttpTestingController;

    beforeEach(() => {
      TestBed.configureTestingModule({
        providers: [
          provideHttpClient(),
          provideHttpClientTesting(),
          { provide: MarkingGateway, useExisting: RestMarkingGateway },
        ],
      });

      gateway = TestBed.inject(MarkingGateway);
      http = TestBed.inject(HttpTestingController);
    });

    afterEach(() => http.verify());

    it('posts the response to the placement and maps the proposal to the shared view model', async () => {
      const pending = firstValueFrom(gateway.proposeEssayMark(request));

      const call = http.expectOne(
        (candidate) =>
          candidate.method === 'POST' &&
          candidate.url.endsWith(`/exams/${request.examId}/items/${request.examItemId}/marking`),
      );
      expect(call.request.body).toEqual(request);
      call.flush(expectedProposal);

      await expect(pending).resolves.toEqual(expectedProposal);
    });
  });

  describe('GraphQL implementation', () => {
    let gateway: MarkingGateway;
    let backend: ApolloTestingController;

    beforeEach(() => {
      TestBed.configureTestingModule({
        imports: [ApolloTestingModule],
        providers: [
          { provide: APOLLO_TESTING_CACHE, useValue: new InMemoryCache({ addTypename: false }) },
          { provide: MarkingGateway, useExisting: GraphQlMarkingGateway },
        ],
      });

      gateway = TestBed.inject(MarkingGateway);
      backend = TestBed.inject(ApolloTestingController);
    });

    afterEach(() => backend.verify());

    it('sends the response as the mutation input and maps the proposal to the same view model', async () => {
      const pending = firstValueFrom(gateway.proposeEssayMark(request));

      const operation = backend.expectOne(MARK_ESSAY_RESPONSE);
      expect(operation.operation.variables['input']).toEqual(request);
      operation.flush({
        data: {
          markEssayResponse: {
            ...expectedProposal,
            confidence: 'HIGH',
            flags: ['TOO_SHORT'],
            criteria: expectedProposal.criteria.map((criterion, index) => ({
              ...criterion,
              met: ['FULLY', 'PARTIALLY', 'NOT_MET'][index],
            })),
          },
        },
      });

      await expect(pending).resolves.toEqual(expectedProposal);
    });

    it('surfaces a declined marking in the shared normalized shape', async () => {
      const pending = firstValueFrom(gateway.proposeEssayMark(request));

      backend.expectOne(MARK_ESSAY_RESPONSE).graphqlErrors([
        {
          message: 'The marker declined to mark this response. Mark it by hand.',
          extensions: { code: 'marking.declined', classification: 'SERVICE_UNAVAILABLE' },
        },
      ]);

      await expect(pending).rejects.toMatchObject({ code: 'marking.declined', kind: 'failure' });
    });
  });
});
