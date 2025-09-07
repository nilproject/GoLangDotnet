package main

import "fmt"
import "strconv"

func getStringWithNum(a ... int) (string) {
	return "test" + strconv.Itoa(1);
}

func getStr(a, b int) (s string) {
	if a == 1 {
		s = "str1\n";
	} else {
		s = "str2\n";
	}

	return;
}

func main() {
	fmt.Print(getStr(1, 2))
	fmt.Print(getStr(2, 3))
	fmt.Print(getStringWithNum(), "\n")
}