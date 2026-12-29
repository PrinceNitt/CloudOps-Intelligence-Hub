import { availableIncidentActions, availableInvestigationActions } from './domain';

describe('availableIncidentActions', () => {
  it.each([
    ['Open', ['mitigate']],
    ['Mitigated', ['resolve']],
    ['Resolved', ['reopen']],
  ] as const)('allows only the next transition from %s', (status, expected) => {
    expect(availableIncidentActions(status)).toEqual(expected);
  });
});

describe('availableInvestigationActions', () => {
  it.each([
    ['New', ['start']],
    ['Collecting', ['analyze']],
    ['Analyzing', ['resolve']],
    ['Resolved', ['reopen']],
  ] as const)('allows only the next transition from %s', (status, expected) => {
    expect(availableInvestigationActions(status)).toEqual(expected);
  });
});
