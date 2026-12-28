## Unity projects

- Always use the official Unity CLI for Unity Editor operations. Read the installed official unity:unity-cli skill before connecting to the Editor.
- Always use Graphify for Unity code dependency and impact analysis. Keep generated graphs outside Assets and verify graph findings against source and saved scene references.
- If either tool is unavailable, diagnose and report the blocker before substituting another workflow.

## Developer handbook

- Update the local documentation website in `Documentation/index.html` as part of every project change. Include the documentation update in the same task.
- Keep affected explanations, setup steps, script links, examples, screenshots and test results accurate. Update supporting files in `Documentation/guide/` as needed. For internal changes, document what developers need to know in the relevant chapter.
- Before finishing, check the affected sections against the implementation and verify that the site works locally without a server. Check changed links and interactive examples.
