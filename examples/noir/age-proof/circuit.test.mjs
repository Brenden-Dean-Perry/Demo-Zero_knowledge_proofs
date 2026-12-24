// These tests run the circuits' rules without building a proof, so they are fast and work offline.
import assert from 'node:assert/strict';
import test from 'node:test';
import { commit, createWitness } from './age-proof.mjs';

const cutoff = 20081224;
const requestId = '01';
const inputs = (committedDate, claimedDate = committedDate) =>
  ({ birthDate: claimedDate, ...commit(committedDate), cutoff, requestId });

test('accepts an adult', () => createWitness(inputs(19900412)));

test('accepts a birthday exactly on the cutoff', () => createWitness(inputs(cutoff)));

test('rejects a birth date after the cutoff', () =>
  assert.rejects(createWitness(inputs(cutoff + 1)), /born after the cutoff/));

test('rejects a lie about the committed date', () =>
  assert.rejects(createWitness(inputs(20150601, 19900412)), /wrong date or salt/));

test('BUG ON PURPOSE: the broken circuit accepts the same lie', () =>
  createWitness(inputs(20150601, 19900412), 'age_check_broken'));
