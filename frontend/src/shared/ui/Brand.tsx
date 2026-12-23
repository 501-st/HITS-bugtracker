import styles from './ui.module.css';

export function Brand() {
  return (
    <div className={styles.brand}>
      <img src="/favicon.svg" alt="" width={36} height={36} />
      <span>BugTracker</span>
    </div>
  );
}
