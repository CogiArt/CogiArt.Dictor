// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

import { HelpTopic } from './help-topic.interface';

/** Texts that are not true on a server install, with the text shown there instead. */
export const SERVER_HELP_TEXT_KEYS: Readonly<Record<string, string>> = {
  'help.mcp-3': 'help.mcp-3-server',
  'help.roles-4': 'help.roles-4-server',
};

export const HELP_TOPICS: readonly HelpTopic[] = [
  { id: 'never-sends', titleKey: 'help.never-sends-title', textKeys: ['help.never-sends-1', 'help.never-sends-2'] },
  { id: 'workflow', titleKey: 'help.workflow-title', textKeys: ['help.workflow-1', 'help.workflow-2', 'help.workflow-3'] },
  { id: 'release', titleKey: 'help.release-title', textKeys: ['help.release-1', 'help.release-2', 'help.release-3'] },
  {
    id: 'placeholders',
    titleKey: 'help.placeholders-title',
    textKeys: ['help.placeholders-1', 'help.placeholders-2', 'help.placeholders-3', 'help.placeholders-4'],
  },
  { id: 'preview', titleKey: 'help.preview-title', textKeys: ['help.preview-1', 'help.preview-2'] },
  { id: 'slides', titleKey: 'help.slides-title', textKeys: ['help.slides-1', 'help.slides-2'] },
  { id: 'model', titleKey: 'help.model-title', textKeys: ['help.model-1', 'help.model-2', 'help.model-3', 'help.model-4'] },
  { id: 'text', titleKey: 'help.text-title', textKeys: ['help.text-1', 'help.text-2'] },
  { id: 'mcp', titleKey: 'help.mcp-title', textKeys: ['help.mcp-1', 'help.mcp-2', 'help.mcp-3'] },
  { id: 'roles', titleKey: 'help.roles-title', textKeys: ['help.roles-1', 'help.roles-2', 'help.roles-3', 'help.roles-4'] },
  { id: 'browser', titleKey: 'help.browser-title', textKeys: ['help.browser-1'] },
];
